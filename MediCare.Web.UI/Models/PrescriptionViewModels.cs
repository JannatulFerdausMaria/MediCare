using System.ComponentModel.DataAnnotations;
using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Prescription list screen (staff).
/// </summary>
public class PrescriptionListViewModel
{
    public DateTime? Date { get; set; } = DateTime.Today;
    public string? Status { get; set; }
    public List<Prescription> Items { get; set; } = new();
}

/// <summary>
/// The prescription screen: medicines, warnings, advice, finalize / revise / print.
/// </summary>
public class PrescriptionScreenViewModel
{
    public PrescriptionDetails Details { get; set; } = null!;

    // Doctor / Admin can change a draft. Nurse only reads and prints.
    public bool CanWrite { get; set; }

    // The add-medicine form (kept filled when it is shown again with an error or warnings).
    public PrescriptionItemForm NewItem { get; set; } = new();

    // Warnings for NewItem that need "Add anyway".
    public List<string> ItemWarnings { get; set; } = new();

    // Warnings shown when Finalize was pressed; need "Finalize anyway".
    public List<string> FinalizeWarnings { get; set; } = new();

    public string? Error { get; set; }
}

/// <summary>
/// One medicine line in the form.
/// </summary>
public class PrescriptionItemForm
{
    [Display(Name = "Medicine")]
    public string MedicineName { get; set; } = string.Empty;

    [Display(Name = "Strength")]
    public string? Strength { get; set; }

    [Display(Name = "Dose")]
    public string Dose { get; set; } = string.Empty;

    [Display(Name = "Frequency")]
    public string Frequency { get; set; } = string.Empty;

    [Display(Name = "Days")]
    public int DurationDays { get; set; }

    [Display(Name = "Quantity")]
    public decimal? Quantity { get; set; }

    [Display(Name = "Instructions")]
    public string? Instructions { get; set; }
}

/// <summary>
/// Revise form: cancels a finalized prescription (reason kept) and makes a new draft copy.
/// </summary>
public class PrescriptionReviseViewModel
{
    public PrescriptionDetails? Details { get; set; }

    [Required(ErrorMessage = "Reason is required.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Reason must be 5 to 300 characters.")]
    [Display(Name = "Reason for the change")]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// The printable prescription (staff and patient).
/// </summary>
public class PrescriptionPrintViewModel
{
    public PrescriptionDetails Details { get; set; } = null!;

    // Where the "Back" button goes.
    public string BackUrl { get; set; } = "/";
}
