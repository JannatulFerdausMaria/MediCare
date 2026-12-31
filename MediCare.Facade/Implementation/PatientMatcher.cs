using System.Text;
using MediCare.DataAccess.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Patient Management (Task 23): decides if two patient records may be the same person.
///   Strong   - same email; same name + same date of birth; same phone + similar name (birth dates do not differ).
///   Possible - same phone but a different name (often a family member sharing one phone),
///              or same phone + similar name but different birth dates (for example father and son).
/// Phone numbers are compared by their digits, so "+880 1711-000000" and "01711000000" are the same.
/// </summary>
public static class PatientMatcher
{
    // Words that are often written or left out ("Md. Rahim" vs "Rahim").
    private static readonly HashSet<string> IgnoredNameWords = new(StringComparer.Ordinal)
    {
        "md", "mohd", "mst", "mr", "mrs", "ms", "miss", "dr"
    };

    // Bangladesh numbers: +8801XXXXXXXXX / 8801XXXXXXXXX / 01XXXXXXXXX / 1XXXXXXXXX -> 01XXXXXXXXX.
    public static string NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());

        if (digits.StartsWith("880") && digits.Length == 13) digits = digits[2..];   // 8801711... -> 01711...
        if (digits.Length == 10 && digits[0] == '1') digits = "0" + digits;          // 1711...    -> 01711...

        return digits;
    }

    // Last digits used to find candidates in the database (Phone LIKE '%tail').
    public static string PhoneTail(string? phone)
    {
        var digits = NormalizePhone(phone);
        return digits.Length > 10 ? digits[^10..] : digits;
    }

    public static string NormalizeName(string? name)
    {
        var sb = new StringBuilder();
        foreach (var c in (name ?? string.Empty).ToLowerInvariant())
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');

        var words = sb.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => !IgnoredNameWords.Contains(w))
            .ToList();

        return string.Join(' ', words);
    }

    public static bool NamesSimilar(string? a, string? b)
    {
        var x = NormalizeName(a);
        var y = NormalizeName(b);
        if (x.Length == 0 || y.Length == 0) return false;
        if (x == y) return true;

        // Same words in another order ("Karim Abdul" / "Abdul Karim").
        var xs = x.Split(' ').OrderBy(w => w, StringComparer.Ordinal);
        var ys = y.Split(' ').OrderBy(w => w, StringComparer.Ordinal);
        if (xs.SequenceEqual(ys)) return true;

        // One name is part of the other ("Rahim Uddin" / "Abdur Rahim Uddin"), at least 2 words.
        var shorter = x.Length <= y.Length ? x : y;
        var longer = x.Length <= y.Length ? y : x;
        return shorter.Contains(' ') && (" " + longer + " ").Contains(" " + shorter + " ");
    }

    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>
    /// Null when the two records do not look like the same person.
    /// </summary>
    public static (string Level, List<string> Reasons)? Compare(PatientMatchRow a, PatientMatchRow b)
    {
        var reasons = new List<string>();
        var strong = false;

        var emailA = NormalizeEmail(a.Email);
        if (emailA.Length > 0 && emailA == NormalizeEmail(b.Email))
        {
            reasons.Add("Same email");
            strong = true;
        }

        var sameName = NamesSimilar(a.FullName, b.FullName);
        var bothDob = a.DateOfBirth.HasValue && b.DateOfBirth.HasValue;
        var sameDob = bothDob && a.DateOfBirth!.Value.Date == b.DateOfBirth!.Value.Date;

        var phoneA = NormalizePhone(a.Phone);
        var samePhone = phoneA.Length >= 6 && phoneA == NormalizePhone(b.Phone);

        if (samePhone && sameName)
        {
            if (bothDob && !sameDob)
            {
                reasons.Add("Same phone and similar name, but different date of birth");
            }
            else
            {
                reasons.Add("Same phone and similar name");
                strong = true;
            }
        }
        else if (samePhone)
        {
            reasons.Add("Same phone, different name (maybe a family member)");
        }

        if (sameName && sameDob)
        {
            reasons.Add("Same name and date of birth");
            strong = true;
        }

        if (reasons.Count == 0) return null;
        return (strong ? DuplicateLevel.Strong : DuplicateLevel.Possible, reasons);
    }
}
