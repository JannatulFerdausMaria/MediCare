using System.ComponentModel.DataAnnotations;
using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Claims list (Task 18): filter, list, totals by status / provider.
/// </summary>
public class ClaimListViewModel
{
    public string? Status { get; set; }
    public string? Search { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public ClaimSummary Summary { get; set; } = new();
    public bool IsBranchScoped { get; set; }
    public bool HasNoBranch { get; set; }
}

/// <summary>
/// Claim screen: details, invoice money, insurer answer / payment forms, history.
/// </summary>
public class ClaimDetailsViewModel
{
    public ClaimDetails Details { get; set; } = null!;
    public string SettleKey { get; set; } = string.Empty;
}

/// <summary>
/// Policies list: search, or one patient's policies.
/// </summary>
public class PolicyListViewModel
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public List<PolicyView> Policies { get; set; } = new();

    // Patients that match the search (to add a policy for them).
    public List<Patient> Patients { get; set; } = new();

    // When the list is for one patient.
    public Patient? Patient { get; set; }
    public long? InvoiceId { get; set; }
}

/// <summary>
/// Add / edit policy form.
/// </summary>
public class PolicyFormViewModel
{
    public long? InsurancePolicyId { get; set; }
    public int PatientId { get; set; }

    // Back to this invoice after saving (policy added from the invoice screen).
    public long? InvoiceId { get; set; }

    [Display(Name = "Insurance company (provider)")]
    public string? ProviderName { get; set; }

    [Display(Name = "Policy number")]
    public string? PolicyNumber { get; set; }

    [Display(Name = "Coverage %")]
    [Range(1, 100, ErrorMessage = "Coverage must be 1 to 100 %.")]
    public decimal CoveragePercent { get; set; }

    [Display(Name = "Coverage limit (BDT, empty = no limit)")]
    [Range(0, 100000000, ErrorMessage = "Coverage limit must be 0 or more.")]
    public decimal? CoverageLimit { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Valid from")]
    public DateTime ValidFrom { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Valid to")]
    public DateTime ValidTo { get; set; } = DateTime.Today.AddYears(1).AddDays(-1);

    [Display(Name = "Notes (what is covered, exclusions ...)")]
    public string? Notes { get; set; }

    // Read-only part.
    public string PatientName { get; set; } = string.Empty;
    public string PatientNo { get; set; } = string.Empty;
    public List<string> Providers { get; set; } = new();
    public string? Error { get; set; }
    public bool HasClaims { get; set; }
}

/// <summary>
/// Patient portal: My Insurance.
/// </summary>
public class PatientInsuranceViewModel
{
    public List<PolicyView> Policies { get; set; } = new();
    public List<InsuranceClaim> Claims { get; set; } = new();
}
