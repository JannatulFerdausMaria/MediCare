using System.Globalization;
using System.Text.RegularExpressions;

namespace MediCare.Framework
{
    /// <summary>
    /// Allowed values for Prescription.Status (Task 9, FR-31).
    /// Flow: Draft (doctor is writing, can change) -> Finalized (locked, can be printed)
    ///       -> Cancelled (only by "Revise": a new Draft copy is made, the old one is kept with the reason).
    /// </summary>
    public static class PrescriptionStatus
    {
        public const string Draft = "Draft";
        public const string Finalized = "Finalized";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Draft, Finalized, Cancelled };
    }

    /// <summary>
    /// Limits for the prescription screens. Change here to change the whole module.
    /// </summary>
    public static class PrescriptionRules
    {
        // When the doctor leaves "Valid until" empty, the prescription is valid this many days after finalize.
        public const int DefaultValidDays = 30;
        public const int MaxValidDays = 365;

        public const int MinDurationDays = 1;
        public const int MaxDurationDays = 365;

        public const decimal MaxQuantity = 1000;
        public const int MaxItems = 30;

        public const int MinReviseReasonLength = 5;
        public const int MaxReviseReasonLength = 300;

        // Number shown on the paper: RX-20261206-000012
        public const string NumberPrefix = "RX-";

        // Suggestions shown in the form (the doctor can still type anything).
        public static readonly string[] FrequencyPresets =
        {
            "1+0+1", "1+1+1", "1+0+0", "0+0+1", "0+1+0", "1+1+1+1", "0+1+1", "1+1+0",
            "Once weekly", "When needed (SOS)"
        };

        public static readonly string[] DosePresets =
        {
            "1 tablet", "2 tablets", "1/2 tablet", "1 capsule", "5 ml", "10 ml", "1 puff", "2 drops", "Apply thin layer"
        };

        public static readonly string[] InstructionPresets =
        {
            "After meal", "Before meal", "Empty stomach", "At bedtime", "With plenty of water"
        };

        private static readonly Regex FrequencyPattern = new(@"^\s*(\d+(?:\.\d+)?)(\s*\+\s*\d+(?:\.\d+)?){1,3}\s*$", RegexOptions.Compiled);
        private static readonly Regex DosePattern = new(@"^\s*(\d+(?:\.\d+)?|\d+\s*/\s*\d+)\s*(tab|tablet|tablets|tabs|cap|capsule|capsules|caps|pc|pcs|piece|pieces)?\s*$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Times per day from a "1+0+1" style frequency (= 2). Null when the frequency is not in that style.
        /// </summary>
        public static decimal? TimesPerDay(string? frequency)
        {
            if (string.IsNullOrWhiteSpace(frequency) || !FrequencyPattern.IsMatch(frequency)) return null;

            return frequency.Split('+').Sum(part => decimal.Parse(part.Trim(), CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Tablets / capsules per time from a dose like "1 tablet", "2 caps", "1/2 tablet" or "1".
        /// Null for liquids, creams etc. (then the doctor types the quantity).
        /// </summary>
        public static decimal? UnitsPerDose(string? dose)
        {
            if (string.IsNullOrWhiteSpace(dose)) return null;

            var m = DosePattern.Match(dose);
            if (!m.Success) return null;

            var number = m.Groups[1].Value.Replace(" ", "");

            if (number.Contains('/'))
            {
                var parts = number.Split('/');
                var bottom = decimal.Parse(parts[1], CultureInfo.InvariantCulture);
                return bottom == 0 ? null : decimal.Parse(parts[0], CultureInfo.InvariantCulture) / bottom;
            }

            return decimal.Parse(number, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Total tablets / capsules for the course, e.g. "1 tablet", "1+0+1", 5 days = 10. Null = cannot calculate.
        /// </summary>
        public static decimal? AutoQuantity(string? dose, string? frequency, int durationDays)
        {
            var perDay = TimesPerDay(frequency);
            var perDose = UnitsPerDose(dose);

            if (perDay is null or 0 || perDose is null or 0 || durationDays <= 0) return null;

            return Math.Ceiling(perDay.Value * perDose.Value * durationDays);
        }
    }

    /// <summary>
    /// Small medicine list for the allergy and duplicate warnings (FR-32).
    /// This is NOT a full drug database. It knows common generic names, a few common brand names
    /// (mapped to the generic) and medicine groups (an allergy to one penicillin warns for all penicillins).
    /// Add more names here; nothing else needs to change.
    /// </summary>
    public static class MedicineSafety
    {
        // Group key -> generic names in that group.
        public static readonly Dictionary<string, string[]> Groups = new()
        {
            ["Penicillin"] = new[] { "penicillin", "amoxicillin", "ampicillin", "cloxacillin", "flucloxacillin", "piperacillin", "phenoxymethylpenicillin", "benzylpenicillin", "amoxiclav", "coamoxiclav" },
            ["Cephalosporin"] = new[] { "cefixime", "cefuroxime", "ceftriaxone", "cefalexin", "cephalexin", "cefadroxil", "cefpodoxime", "ceftazidime", "cefepime", "cephradine", "cefotaxime" },
            ["Sulfa"] = new[] { "sulfamethoxazole", "cotrimoxazole", "sulfasalazine", "sulfadiazine", "sulphamethoxazole" },
            ["NSAID"] = new[] { "ibuprofen", "diclofenac", "naproxen", "aspirin", "ketorolac", "aceclofenac", "mefenamic", "indomethacin", "etoricoxib", "celecoxib", "piroxicam", "ketoprofen" },
            ["Macrolide"] = new[] { "azithromycin", "clarithromycin", "erythromycin" },
            ["Quinolone"] = new[] { "ciprofloxacin", "levofloxacin", "moxifloxacin", "ofloxacin", "norfloxacin" },
            ["Tetracycline"] = new[] { "doxycycline", "tetracycline", "minocycline" },
            ["Opioid"] = new[] { "tramadol", "morphine", "codeine", "pethidine", "tapentadol", "fentanyl" },
            ["Proton pump inhibitor"] = new[] { "omeprazole", "esomeprazole", "pantoprazole", "rabeprazole", "lansoprazole" },
            ["Antihistamine"] = new[] { "cetirizine", "levocetirizine", "fexofenadine", "loratadine", "desloratadine", "chlorpheniramine", "rupatadine" },
        };

        // Words people write in the allergy note -> group key.
        public static readonly Dictionary<string, string> GroupAliases = new()
        {
            ["penicillin"] = "Penicillin", ["penicillins"] = "Penicillin",
            ["cephalosporin"] = "Cephalosporin", ["cephalosporins"] = "Cephalosporin",
            ["sulfa"] = "Sulfa", ["sulpha"] = "Sulfa", ["sulfonamide"] = "Sulfa", ["sulfonamides"] = "Sulfa",
            ["nsaid"] = "NSAID", ["nsaids"] = "NSAID", ["painkiller"] = "NSAID",
            ["macrolide"] = "Macrolide", ["macrolides"] = "Macrolide",
            ["quinolone"] = "Quinolone", ["quinolones"] = "Quinolone", ["fluoroquinolone"] = "Quinolone", ["fluoroquinolones"] = "Quinolone",
            ["tetracyclines"] = "Tetracycline",
            ["opioid"] = "Opioid", ["opioids"] = "Opioid",
        };

        // Common brand names (Bangladesh) -> generic name. Lower case.
        public static readonly Dictionary<string, string> Brands = new()
        {
            ["napa"] = "paracetamol", ["ace"] = "paracetamol", ["acetaminophen"] = "paracetamol", ["renova"] = "paracetamol",
            ["seclo"] = "omeprazole", ["losectil"] = "omeprazole",
            ["sergel"] = "esomeprazole", ["maxpro"] = "esomeprazole", ["nexum"] = "esomeprazole",
            ["pantonix"] = "pantoprazole", ["finix"] = "rabeprazole",
            ["fexo"] = "fexofenadine", ["alatrol"] = "cetirizine", ["atrizin"] = "cetirizine",
            ["monas"] = "montelukast", ["montene"] = "montelukast",
            ["zimax"] = "azithromycin", ["azithrocin"] = "azithromycin", ["tridosil"] = "azithromycin",
            ["moxacil"] = "amoxicillin", ["tycil"] = "amoxicillin", ["fimoxyl"] = "amoxicillin",
            ["flucloxin"] = "flucloxacillin", ["phylopen"] = "flucloxacillin",
            ["cef"] = "cefixime", ["cefim"] = "cefixime", ["triocim"] = "cefixime",
            ["axetil"] = "cefuroxime", ["kilbac"] = "cefuroxime",
            ["ciprocin"] = "ciprofloxacin", ["neofloxin"] = "ciprofloxacin", ["levox"] = "levofloxacin",
            ["flexi"] = "aceclofenac", ["clofenac"] = "diclofenac", ["voltalin"] = "diclofenac", ["naprosyn"] = "naproxen",
            ["ecosprin"] = "aspirin", ["disprin"] = "aspirin",
            ["tramal"] = "tramadol", ["anadol"] = "tramadol",
            ["filmet"] = "metronidazole", ["amodis"] = "metronidazole",
            ["comet"] = "metformin", ["bislol"] = "bisoprolol", ["osartil"] = "losartan", ["camlodin"] = "amlodipine",
            ["cotrim"] = "cotrimoxazole", ["septrin"] = "cotrimoxazole",
            ["doxicap"] = "doxycycline", ["histacin"] = "chlorpheniramine",
        };

        // Words that are not medicine names (dosage forms, units, marketing words).
        private static readonly HashSet<string> StopWords = new()
        {
            "tab", "tabs", "tablet", "tablets", "cap", "caps", "capsule", "capsules", "syp", "syrup", "susp", "suspension",
            "inj", "injection", "drop", "drops", "cream", "ointment", "oint", "gel", "lotion", "spray", "inhaler", "powder", "sachet",
            "mg", "ml", "mcg", "gm", "iu", "sr", "xr", "er", "cr", "mr", "ds", "dt", "plus", "extra", "forte", "rapid", "kids",
            "paediatric", "pediatric", "vitamin", "complex", "and", "with", "the", "for", "eye", "ear", "nasal", "oral", "solution", "max", "mups"
        };

        // Allergy note text that means "no allergy".
        private static readonly Regex NoAllergyPattern = new(@"^(none|nil|no|nkda|n/?a|not known|unknown|no known( drug)? allerg(y|ies)|no allerg(y|ies)|no drug allerg(y|ies))\.?$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex WordPattern = new(@"[a-z]+", RegexOptions.Compiled);

        /// <summary>
        /// Generic names a medicine line stands for, e.g. "Napa 500 mg tab" -> { paracetamol }, "Amoxicillin 500" -> { amoxicillin }.
        /// Unknown words are kept as they are, so the same unknown brand still matches itself.
        /// </summary>
        public static HashSet<string> Generics(string? medicineName)
        {
            var result = new HashSet<string>();

            foreach (var word in Words(medicineName))
            {
                result.Add(Brands.TryGetValue(word, out var generic) ? generic : word);
            }

            // "Co-amoxiclav" / "co-trimoxazole": also try the joined name.
            var joined = string.Concat(Words(medicineName));
            if (Brands.TryGetValue(joined, out var g)) result.Add(g);
            if (Groups.Values.Any(list => list.Contains(joined))) result.Add(joined);

            return result;
        }

        /// <summary>Groups (Penicillin, NSAID, ...) that a set of generic names belongs to.</summary>
        public static HashSet<string> GroupsOf(IEnumerable<string> generics)
        {
            var set = generics.ToHashSet();
            return Groups.Where(gr => gr.Value.Any(set.Contains)).Select(gr => gr.Key).ToHashSet();
        }

        /// <summary>
        /// Splits an allergy note into separate allergies. "Penicillin, sulfa; dust" -> 3 entries.
        /// "None" / "No known drug allergy" -> empty.
        /// </summary>
        public static List<string> SplitAllergies(string? note)
        {
            if (string.IsNullOrWhiteSpace(note)) return new List<string>();

            return Regex.Split(note, @"[,;\n\r/]+|\band\b", RegexOptions.IgnoreCase)
                .Select(e => e.Trim().Trim('.', '-', '*'))
                .Where(e => e.Length > 1 && !NoAllergyPattern.IsMatch(e))
                .ToList();
        }

        /// <summary>
        /// Why this medicine may hit this allergy, or null when it does not.
        /// Checks: same generic / brand, the allergy names a group (e.g. "Penicillin"), or the allergy
        /// is a medicine from the same group (cross-reaction).
        /// </summary>
        public static string? AllergyReason(string medicineName, string allergy)
        {
            var medicine = Generics(medicineName);
            if (medicine.Count == 0) return null;

            var medicineGroups = GroupsOf(medicine);
            var allergyWords = Words(allergy).ToList();
            var allergyGenerics = Generics(allergy);

            if (allergyGenerics.Overlaps(medicine))
            {
                return "same medicine";
            }

            foreach (var word in allergyWords)
            {
                if (GroupAliases.TryGetValue(word, out var group) && medicineGroups.Contains(group))
                {
                    return $"{group} group";
                }
            }

            var shared = GroupsOf(allergyGenerics).Intersect(medicineGroups).FirstOrDefault();
            return shared is null ? null : $"same group ({shared})";
        }

        private static IEnumerable<string> Words(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) yield break;

            foreach (Match m in WordPattern.Matches(text.ToLowerInvariant()))
            {
                if (m.Value.Length >= 3 && !StopWords.Contains(m.Value))
                {
                    yield return m.Value;
                }
            }
        }
    }
}
