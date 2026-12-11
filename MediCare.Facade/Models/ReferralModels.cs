using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Facade.Models;

/// <summary>
/// Result of a referral action (create, accept, decline, complete, cancel).
/// Success = false means nothing was saved; Error tells the user why.
/// </summary>
public class ReferralResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public string? Message { get; private set; }
    public Referral? Referral { get; private set; }

    public static ReferralResult Ok(Referral referral, string? message = null)
        => new() { Success = true, Referral = referral, Message = message };

    public static ReferralResult Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>
/// What the referring doctor typed on the "Refer patient" form.
/// ToBranchDepartmentId = the department at a branch (required).
/// ToAssignmentId = a doctor in that department (DoctorBranchDepartmentId). Null = "any doctor of the department".
/// </summary>
public class ReferralCreateInput
{
    public long ConsultationId { get; set; }
    public int ToBranchDepartmentId { get; set; }
    public int? ToAssignmentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? ClinicalSummary { get; set; }
}

/// <summary>
/// One doctor at one department of one branch (a row of DoctorBranchDepartment), for the form's dropdowns.
/// </summary>
public class ReferralTargetOption
{
    public int AssignmentId { get; set; }
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int BranchDepartmentId { get; set; }
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
}

/// <summary>
/// Who is looking at referrals, and what they may see.
///   Admin          - everything.
///   Branch Manager - referrals from / to their branches (UserBranch), read-only, no clinical records.
///   Doctor         - referrals they made, and referrals sent to them or to one of their departments.
/// </summary>
public class ReferralViewer
{
    public string UserId { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public bool IsBranchManager { get; set; }

    // The Doctor record linked to this login (null = not a linked doctor).
    public int? DoctorId { get; set; }
    public bool DoctorIsActive { get; set; }

    // BranchDepartmentIds where this doctor works now (active assignments).
    public List<int> BranchDepartmentIds { get; set; } = new();

    // BranchDepartmentId -> this doctor's DoctorBranchDepartmentId there.
    public Dictionary<int, int> AssignmentByBranchDepartment { get; set; } = new();

    // Branch Manager scope.
    public List<int> BranchIds { get; set; } = new();

    public bool IsDoctor => DoctorId.HasValue;
}

/// <summary>
/// One referral and what the current user may do with it.
/// </summary>
public class ReferralView
{
    public Referral Referral { get; set; } = null!;

    public bool IsReferringDoctor { get; set; }
    public bool IsReferredDoctor { get; set; }

    // Record access is still running (open status and AccessExpiresAt not passed).
    public bool AccessActive { get; set; }

    public bool CanOpenRecords { get; set; }
    public bool CanAccept { get; set; }
    public bool CanDecline { get; set; }
    public bool CanComplete { get; set; }
    public bool CanCancel { get; set; }

    // Shown status: an open referral past its access end shows as Expired even before the job runs.
    public string DisplayStatus { get; set; } = string.Empty;

    public string ToText => ReferralText.To(Referral);
    public string FromText => ReferralText.From(Referral);
}

/// <summary>
/// The patient's records the referred doctor can read (time-limited).
/// </summary>
public class ReferralRecords
{
    public ReferralView View { get; set; } = null!;
    public PatientHistory History { get; set; } = null!;
    public List<Prescription> Prescriptions { get; set; } = new();
    public List<KnownAllergy> Allergies { get; set; } = new();
}

/// <summary>
/// One line of the referral's history (from the audit log).
/// </summary>
public class ReferralHistoryItem
{
    public DateTime At { get; set; }
    public string Action { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string? Details { get; set; }
}

/// <summary>
/// Text helpers so every screen writes the "from" and "to" of a referral the same way.
/// </summary>
public static class ReferralText
{
    public static string Place(DoctorBranchDepartment? a)
    {
        var bd = a?.BranchDepartment;
        if (bd is null) return "";
        return $"{bd.Department?.DepartmentName} · {bd.Branch?.BranchName}";
    }

    public static string From(Referral r)
    {
        var place = Place(r.FromDoctorBranchDepartment);
        return string.IsNullOrEmpty(place) ? r.FromDoctor?.FullName ?? "" : $"{r.FromDoctor?.FullName} ({place})";
    }

    public static string To(Referral r)
    {
        var place = Place(r.ToDoctorBranchDepartment);
        var doctor = r.ToDoctor?.FullName ?? "Any doctor";
        return string.IsNullOrEmpty(place) ? doctor : $"{doctor} ({place})";
    }

    // An open referral whose access time has passed shows as Expired even before the background job runs.
    public static string Status(Referral r, DateTime now)
        => ReferralStatus.IsOpen(r.Status) && r.AccessExpiresAt.HasValue && r.AccessExpiresAt.Value < now
            ? ReferralStatus.Expired
            : r.Status;
}
