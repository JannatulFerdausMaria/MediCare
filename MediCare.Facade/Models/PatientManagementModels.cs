using MediCare.DataAccess.Models;
using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Facade.Models;

/// <summary>
/// Patient Management (Task 23): staff patient list filter.
/// </summary>
public class PatientFilter
{
    // Name, phone, Patient No or email.
    public string? Q { get; set; }

    // "" = active and inactive, "active", "inactive".
    public string? Status { get; set; } = "active";
}

public class PatientListModel
{
    public PatientFilter Filter { get; set; } = new();
    public List<Patient> Patients { get; set; } = new();
    public int MaxRows { get; set; } = PatientRules.MaxListRows;
}

/// <summary>
/// The details staff can type for a patient (register and edit).
/// Patient No, login account and status are not changed here.
/// </summary>
public class PatientDetailsInput
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Email { get; set; }
    public string? BloodGroup { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? GuardianName { get; set; }
    public string? GuardianPhone { get; set; }
    public string? EmergencyContact { get; set; }
}

/// <summary>
/// Another patient record that may be the same person.
/// </summary>
public class DuplicateMatch
{
    public PatientMatchRow Patient { get; set; } = new();
    public string Level { get; set; } = DuplicateLevel.Possible;
    public List<string> Reasons { get; set; } = new();

    public bool IsStrong => Level == DuplicateLevel.Strong;
}

/// <summary>
/// Two active patient records that may be the same person (duplicate list).
/// First = the older record (usually the one to keep).
/// </summary>
public class DuplicatePair
{
    public PatientMatchRow First { get; set; } = new();
    public PatientMatchRow Second { get; set; } = new();
    public string Level { get; set; } = DuplicateLevel.Possible;
    public List<string> Reasons { get; set; } = new();

    public bool IsStrong => Level == DuplicateLevel.Strong;
}

public class DuplicateListModel
{
    public List<DuplicatePair> Pairs { get; set; } = new();
    public int StrongCount { get; set; }
    public int PossibleCount { get; set; }
    public int PatientsScanned { get; set; }
    public bool IsCut { get; set; }
    public string? Level { get; set; }   // filter: null = all
}

/// <summary>
/// A patient's profile for staff.
/// </summary>
public class PatientProfile
{
    public Patient Patient { get; set; } = null!;
    public PatientLinkCounts Counts { get; set; } = new();

    // Only appointments in the user's branches.
    public List<PatientVisitRow> RecentVisits { get; set; } = new();
    public string BranchText { get; set; } = string.Empty;

    // Other active records that may be the same person.
    public List<DuplicateMatch> PossibleDuplicates { get; set; } = new();

    // Set when this record was merged into another one.
    public Patient? MergedInto { get; set; }
}

/// <summary>
/// One field copied from the duplicate to the kept record during a merge (only empty fields are filled).
/// </summary>
public class MergeFieldFill
{
    public string Field { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

/// <summary>
/// What a merge will do. Error set = the merge is not allowed.
/// </summary>
public class MergePreview
{
    public Patient Keep { get; set; } = null!;
    public Patient Duplicate { get; set; } = null!;
    public PatientLinkCounts KeepCounts { get; set; } = new();
    public PatientLinkCounts DuplicateCounts { get; set; } = new();
    public List<MergeFieldFill> FieldsToFill { get; set; } = new();
    public List<string> Reasons { get; set; } = new();     // why the two look like the same person (may be empty)
    public string? Level { get; set; }

    // Login account handling.
    public bool MovesLogin { get; set; }          // only the duplicate has a login: it moves to the kept record
    public bool BothHaveLogin { get; set; }       // the duplicate's login will show no records any more

    public string? Error { get; set; }
    public bool CanMerge => Error == null;
}

public class MergeResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public PatientLinkCounts Moved { get; set; } = new();
    public List<MergeFieldFill> FilledFields { get; set; } = new();
    public bool MovedLogin { get; set; }
    public string KeepNo { get; set; } = string.Empty;
    public string DuplicateNo { get; set; } = string.Empty;

    public static MergeResult Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>
/// Register / save result. Patient is set on success.
/// </summary>
public class PatientSaveResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public Patient? Patient { get; set; }

    // Old values of the changed fields (for the audit row), field name -> old value.
    public Dictionary<string, string?> Changes { get; set; } = new();

    public static PatientSaveResult Fail(string error) => new() { Success = false, Error = error };
}
