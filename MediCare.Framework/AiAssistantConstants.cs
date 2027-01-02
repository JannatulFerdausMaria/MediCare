using System.Text.RegularExpressions;

namespace MediCare.Framework
{
    /// <summary>
    /// MediCare AI Assistant (Task 16, FR-61 to FR-75).
    /// AIInteractionLog.Purpose values (max 100 characters). One row is written for every AI request.
    /// </summary>
    public static class AiPurpose
    {
        // Patient Health Assistant
        public const string PatientFaq = "PatientFaq";                     // booking, payment, branches, how-to
        public const string PatientSymptomGuide = "PatientSymptomGuide";   // which department to visit (never a diagnosis)
        public const string PatientEmergency = "PatientEmergency";         // red-flag words: go to emergency now
        public const string PatientMyInfo = "PatientMyInfo";               // own appointments / prescriptions in plain words

        // Doctor
        public const string DoctorNoteDraft = "DoctorNoteDraft";           // draft clinical notes: needs approval (FR-70)
        public const string DoctorHistorySummary = "DoctorHistorySummary"; // summary of earlier visits

        // Admin / Branch Manager
        public const string AdminDataQuestion = "AdminDataQuestion";       // numbers from the report module

        // Chat box on every page (Task 28): visitors, patients and staff
        public const string ChatBox = "ChatBox";
        public const string ChatBoxEmergency = "ChatBoxEmergency";

        public static readonly string[] All =
        {
            ChatBox, ChatBoxEmergency, PatientFaq, PatientSymptomGuide, PatientEmergency, PatientMyInfo,
            DoctorNoteDraft, DoctorHistorySummary, AdminDataQuestion
        };

        public static string Label(string purpose) => purpose switch
        {
            PatientFaq => "Patient: general question",
            PatientSymptomGuide => "Patient: which department",
            PatientEmergency => "Patient: EMERGENCY words",
            PatientMyInfo => "Patient: my appointments / prescriptions",
            DoctorNoteDraft => "Doctor: clinical note draft",
            DoctorHistorySummary => "Doctor: patient history summary",
            AdminDataQuestion => "Admin: data question",
            ChatBox => "Chat box: general question",
            ChatBoxEmergency => "Chat box: EMERGENCY words",
            _ => purpose
        };
    }

    /// <summary>
    /// AIInteractionLog.ApprovalStatus values (max 20 characters).
    /// </summary>
    public static class AiApprovalStatus
    {
        public const string NotRequired = "NotRequired";   // an answer only, nothing is saved in a medical record
        public const string Pending = "Pending";           // a draft waiting for the doctor
        public const string Approved = "Approved";         // doctor approved the draft as it was
        public const string Edited = "ApprovedEdited";     // doctor changed the text, then approved
        public const string Rejected = "Rejected";         // doctor threw the draft away

        public static readonly string[] All = { NotRequired, Pending, Approved, Edited, Rejected };

        public static string Label(string status) => status switch
        {
            NotRequired => "Answer only",
            Pending => "Waiting for doctor",
            Approved => "Approved",
            Edited => "Approved (edited)",
            Rejected => "Rejected",
            _ => status
        };

        public static string Badge(string status) => status switch
        {
            Pending => "bg-warning text-dark",
            Approved => "bg-success",
            Edited => "bg-success",
            Rejected => "bg-danger",
            _ => "bg-secondary"
        };
    }

    /// <summary>
    /// AuditLog.Action values written by the AI module.
    /// </summary>
    public static class AiAuditAction
    {
        public const string DraftApproved = "AIDraftApproved";
        public const string DraftRejected = "AIDraftRejected";
    }

    /// <summary>
    /// Who is using the assistant (also AIInteractionLog.UserRole).
    /// </summary>
    public static class AiAudience
    {
        public const string Patient = AppRoles.Patient;
        public const string Doctor = AppRoles.Doctor;
        public const string Admin = AppRoles.SystemAdministrator;
        public const string BranchManager = AppRoles.BranchManager;
    }

    /// <summary>
    /// Limits and fixed texts of the AI module. Change here to change the whole module.
    /// </summary>
    public static class AiRules
    {
        public const int MaxQuestionLength = 500;
        public const int MaxRoughNoteLength = 3000;
        public const int MaxInputSummaryLength = 1000;
        public const int DefaultDailyLimit = 50;
        public const int ChatHistoryRows = 10;
        public const int LogPageSize = 50;
        public const int MaxHistoryVisits = 5;
        public const int MinRejectReasonLength = 3;
        public const int MaxRejectReasonLength = 300;

        // National emergency number (Bangladesh).
        public const string EmergencyNumber = "999";

        // Shown under every patient answer (FR-75: the assistant never diagnoses or prescribes).
        public const string PatientDisclaimer =
            "This assistant gives general information only. It is not a diagnosis or a prescription. " +
            "Please talk to a doctor for medical advice. In an emergency call " + EmergencyNumber + " or go to the nearest emergency department.";

        public const string DoctorDisclaimer =
            "AI draft. Check every line. Nothing is saved in the medical record until you approve it.";

        public const string AdminDisclaimer =
            "Numbers come from the Reports module (same filters, same branch access). Check important numbers on the Reports screen.";

        public const string ProviderRuleBased = "Rule-based (built-in)";

        // Doctor AI drafts only these notes. Diagnosis and Allergies are always written by the doctor.
        public static readonly string[] DraftNoteTypes = { ClinicalNoteType.ChiefComplaint, ClinicalNoteType.ClinicalNotes, ClinicalNoteType.Plan };

        private static readonly Regex Email = new(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", RegexOptions.Compiled);
        private static readonly Regex Phone = new(@"(\+?\d[\d\s\-]{7,}\d)", RegexOptions.Compiled);

        /// <summary>
        /// Hides phone numbers and e-mail addresses (privacy). Used before logging and before
        /// sending anything to an online model.
        /// </summary>
        public static string Mask(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var masked = Email.Replace(text.Trim(), "[email]");
            return Phone.Replace(masked, "[phone]");
        }

        public static string Cut(string? text, int max)
            => string.IsNullOrEmpty(text) ? string.Empty : text.Length > max ? text[..max] : text;
    }

    /// <summary>
    /// Words that mean "this may be an emergency" (English + common Banglish).
    /// When one is found the assistant does not suggest a department or booking: it tells the patient to get help now.
    /// </summary>
    public static class AiRedFlags
    {
        public static readonly string[] Emergency =
        {
            "chest pain", "pain in chest", "heart attack", "can't breathe", "cannot breathe", "cant breathe",
            "difficulty breathing", "shortness of breath", "not breathing", "unconscious", "fainted", "passed out",
            "seizure", "fits", "convulsion", "severe bleeding", "bleeding a lot", "heavy bleeding", "vomiting blood",
            "blood in vomit", "stroke", "face drooping", "slurred speech", "one side weak", "paralysis",
            "poison", "overdose", "snake bite", "severe burn", "electric shock", "accident", "head injury",
            "bleeding in pregnancy", "baby not moving", "very high fever", "stiff neck",
            // Banglish
            "buke betha", "buke batha", "buke chap", "shash koshto", "shas koshto", "nisshash nite parchi na",
            "oggan", "ogyan", "khichuni", "onek rokto", "rokto bomi", "bish kheyeche", "shap kamor", "stroke korse",
            // Bangla (Task 28)
            "বুকে ব্যথা", "বুকে ব্যাথা", "বুকে চাপ", "শ্বাসকষ্ট", "শ্বাস কষ্ট", "শ্বাস নিতে", "অজ্ঞান", "খিঁচুনি", "অনেক রক্ত",
            "রক্ত বমি", "রক্তবমি", "বিষ খে", "সাপের কামড়", "সাপে কাম", "স্ট্রোক", "হার্ট অ্যাটাক", "দুর্ঘটনা"
        };

        public static readonly string[] SelfHarm =
        {
            "suicide", "kill myself", "end my life", "want to die", "self harm", "self-harm", "hurt myself",
            "atmohotta", "morte chai", "bachte chai na",
            "আত্মহত্যা", "মরতে চাই", "বাঁচতে চাই না"
        };

        public static bool IsSelfHarm(string text) => ContainsAny(text, SelfHarm);

        public static bool IsEmergency(string text) => ContainsAny(text, Emergency);

        public static bool ContainsAny(string text, IEnumerable<string> words)
            => words.Any(w => AiText.HasWord(text, w));
    }

    /// <summary>
    /// Small text helpers for the rule-based assistant.
    /// </summary>
    public static class AiText
    {
        // True when the text has the word / phrase at a word start ("pregnan" finds "pregnant", "fits" does not find "benefits").
        public static bool HasWord(string? text, string word)
            => !string.IsNullOrEmpty(text) &&
               Regex.IsMatch(text.Normalize(), @"(?<![A-Za-z0-9])" + Regex.Escape(word.Normalize()), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static bool HasAny(string? text, params string[] words) => words.Any(w => HasWord(text, w));
    }

    /// <summary>
    /// Symptom words -> department name hints. The hint is matched against the real active departments
    /// (name contains the hint), so the assistant only suggests departments the hospital has.
    /// </summary>
    public static class AiSymptomMap
    {
        public sealed record Rule(string Topic, string[] Words, string[] DepartmentHints);

        public static readonly Rule[] Rules =
        {
            new("heart / blood pressure", new[] { "heart", "palpitation", "হৃদরোগ", "রক্তচাপ", "প্রেশার", "blood pressure", "bp high", "hypertension", "chest" },
                new[] { "cardio", "heart" }),
            new("skin", new[] { "skin", "rash", "itch", "acne", "pimple", "eczema", "allergy on skin", "চুলকানি", "ফুসকুড়ি", "চর্ম", "hair fall", "chulkani" },
                new[] { "derma", "skin" }),
            new("child health", new[] { "child", "baby", "infant", "শিশু", "বাচ্চা", "my son", "my daughter", "my kid", "kids", "bachcha", "shishu" },
                new[] { "pedia", "child", "shishu" }),
            new("women's health / pregnancy", new[] { "pregnan", "period", "menstrua", "গর্ভ", "মাসিক", "pcos", "white discharge", "gorbho" },
                new[] { "gyn", "obst", "women" }),
            new("bones / joints", new[] { "bone", "joint", "fracture", "back pain", "knee", "shoulder", "sprain", "কোমর ব্যথা", "হাড়", "হাঁটু", "arthritis", "komor betha" },
                new[] { "ortho", "bone" }),
            new("eyes", new[] { "eye", "vision", "blurred", "cataract", "চোখ", "red eye", "chokh" },
                new[] { "ophthal", "eye" }),
            new("ear, nose, throat", new[] { "ear pain", "earache", "কান ব্যথা", "গলা ব্যথা", "nose", "throat", "sinus", "tonsil", "hearing", "kaan", "gola betha" },
                new[] { "ent", "ear" }),
            new("teeth", new[] { "tooth", "teeth", "gum", "dental", "দাঁত", "daat", "dat betha" },
                new[] { "dent", "oral" }),
            new("brain / nerves", new[] { "headache", "migraine", "মাথা ব্যথা", "মাথাব্যথা", "dizzy", "numbness", "feel numb", "tingling", "memory", "matha betha" },
                new[] { "neuro" }),
            new("stomach", new[] { "stomach", "abdominal", "abdomen", "diarrh", "vomit", "acidity", "gastric", "পেট ব্যথা", "পেটে ব্যথা", "গ্যাস্ট্রিক", "constipation", "liver", "jaundice", "pet betha" },
                new[] { "gastro", "liver", "medicine" }),
            new("kidney / urine", new[] { "urine", "kidney", "burning urine", "stone", "prostate", "কিডনি", "প্রস্রাব" },
                new[] { "uro", "nephro", "kidney" }),
            new("lungs / breathing", new[] { "cough", "asthma", "কাশি", "হাঁপানি", "wheez", "breath", "tb", "kashi" },
                new[] { "pulmo", "chest", "respir", "medicine" }),
            new("diabetes / hormones", new[] { "diabet", "sugar", "thyroid", "ডায়াবেটিস", "hormone" },
                new[] { "endo", "diabet", "medicine" }),
            new("mental health", new[] { "anxiety", "depress", "মানসিক", "দুশ্চিন্তা", "stress", "sleep", "panic", "mon kharap" },
                new[] { "psych", "mental" }),
            new("general / fever", new[] { "fever", "cold", "flu", "জ্বর", "সর্দি", "দুর্বল", "weak", "tired", "body pain", "jor", "thanda" },
                new[] { "medicine", "general" })
        };

        // Used when no rule matches but the patient described a problem.
        public static readonly string[] GeneralHints = { "medicine", "general" };
    }
}
