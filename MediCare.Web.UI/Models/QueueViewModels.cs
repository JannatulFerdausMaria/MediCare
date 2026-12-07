using System.ComponentModel.DataAnnotations;
using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Reception check-in screen: today's appointments (with token) and today's walk-in tokens.
/// </summary>
public class CheckInViewModel
{
    public DateTime Date { get; set; } = DateTime.Today;
    public int? AssignmentId { get; set; }
    public List<CheckInRow> Rows { get; set; } = new();
    public List<QueueToken> WalkIns { get; set; } = new();
}

/// <summary>
/// Walk-in token page: find patient, choose doctor, give token.
/// </summary>
public class WalkInViewModel
{
    public string? Search { get; set; }
    public List<Patient> Matches { get; set; } = new();
    public Patient? Patient { get; set; }
    public int? AssignmentId { get; set; }
}

/// <summary>
/// Reception registers a patient who has no online account (FR-22, minimal).
/// </summary>
public class WalkInPatientViewModel
{
    [Required, StringLength(150)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public string Gender { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Date of Birth")]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    // Patients that already use this phone number. Shown so reception can pick one instead.
    public List<Patient> Duplicates { get; set; } = new();

    // Ticked when reception checked the list and still wants a new patient (for example a family member).
    public bool IgnoreDuplicates { get; set; }
}

/// <summary>
/// Doctor / Nurse queue screen.
/// </summary>
public class QueueScreenViewModel
{
    public int? AssignmentId { get; set; }
    public string? AssignmentName { get; set; }
    public QueueBoard? Board { get; set; }
}

/// <summary>
/// Printable token slip.
/// </summary>
public class TokenSlipViewModel
{
    public QueueToken Token { get; set; } = null!;
    public int Ahead { get; set; }
}
