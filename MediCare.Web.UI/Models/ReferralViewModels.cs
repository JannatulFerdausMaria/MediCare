using System.ComponentModel.DataAnnotations;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Staff referral list (Task 17). Tabs: received (to me / my departments), sent (by me), all (Admin / Branch Manager).
/// </summary>
public class ReferralListViewModel
{
    public const string TabReceived = "received";
    public const string TabSent = "sent";
    public const string TabAll = "all";

    public string Tab { get; set; } = TabReceived;
    public string? Status { get; set; }
    public string? Search { get; set; }

    public bool ShowDoctorTabs { get; set; }
    public bool ShowAllTab { get; set; }
    public int PendingCount { get; set; }

    // Branch Manager: their branches only (empty = no branch given yet).
    public bool IsBranchScoped { get; set; }
    public bool HasNoBranch { get; set; }

    public List<ReferralView> Items { get; set; } = new();
}

/// <summary>
/// "Refer patient" form (from a consultation).
/// </summary>
public class ReferralCreateViewModel
{
    public long ConsultationId { get; set; }

    [Required(ErrorMessage = "Choose the department to refer to.")]
    [Display(Name = "Department / Branch")]
    public int? ToBranchDepartmentId { get; set; }

    // Empty = any doctor of the department.
    [Display(Name = "Doctor")]
    public int? ToAssignmentId { get; set; }

    [Required(ErrorMessage = "Write the reason for the referral.")]
    [StringLength(ReferralRules.MaxReasonLength, MinimumLength = ReferralRules.MinReasonLength,
        ErrorMessage = "Reason must be 5 to 1000 characters.")]
    [Display(Name = "Reason for referral")]
    public string Reason { get; set; } = string.Empty;

    [StringLength(ReferralRules.MaxSummaryLength, ErrorMessage = "Clinical summary is too long (max 4000 characters).")]
    [Display(Name = "Clinical summary for the referred doctor")]
    public string? ClinicalSummary { get; set; }

    // Read-only part of the screen.
    public string PatientName { get; set; } = string.Empty;
    public string PatientNo { get; set; } = string.Empty;
    public string FromDoctorName { get; set; } = string.Empty;
    public DateTime ConsultationDate { get; set; }
    public int AccessDays { get; set; }
    public int FromDoctorId { get; set; }
    public List<ReferralTargetOption> Targets { get; set; } = new();
}

/// <summary>
/// One referral (details screen).
/// </summary>
public class ReferralDetailsViewModel
{
    public ReferralView View { get; set; } = null!;
    public List<ReferralHistoryItem> History { get; set; } = new();

    // Clinical summary / reason are hidden from the Branch Manager (not clinical staff).
    public bool ShowClinical { get; set; }
}
