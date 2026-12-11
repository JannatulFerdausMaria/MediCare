using System.ComponentModel.DataAnnotations;
using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Consultation list screen (staff).
/// </summary>
public class ConsultationListViewModel
{
    public DateTime? Date { get; set; } = DateTime.Today;
    public string? Status { get; set; }
    public List<Consultation> Items { get; set; } = new();
}

/// <summary>
/// The consultation screen: patient header, vitals, notes, finalize / amend.
/// </summary>
public class ConsultationScreenViewModel
{
    public ConsultationDetails Details { get; set; } = null!;

    // Can this login write notes (Doctor / Admin)? Nurses record vitals only.
    public bool CanWrite { get; set; }

    // Previous visits of this patient (for the small "last visits" box).
    public int PreviousVisitCount { get; set; }

    public VitalFormModel Vitals { get; set; } = new();

    // Prescriptions written in this consultation (Task 9), newest first.
    public List<Prescription> Prescriptions { get; set; } = new();

    // Drug allergies written in any consultation of this patient (Task 9).
    public List<KnownAllergy> Allergies { get; set; } = new();

    // MediCare AI Assistant card (Task 16). Null = AI is off for doctors.
    public AiConsultationCardViewModel? Ai { get; set; }

    // Referrals made from this consultation (Task 17).
    public List<ReferralView> Referrals { get; set; } = new();
}

/// <summary>
/// Vitals form. All fields optional, but at least one is needed.
/// </summary>
public class VitalFormModel
{
    [Display(Name = "BP (mmHg)")]
    [StringLength(20)]
    public string? BloodPressure { get; set; }

    [Display(Name = "Pulse (bpm)")]
    public decimal? Pulse { get; set; }

    [Display(Name = "Temp (°F)")]
    public decimal? Temperature { get; set; }

    [Display(Name = "SpO2 (%)")]
    public decimal? SpO2 { get; set; }

    [Display(Name = "Weight (kg)")]
    public decimal? Weight { get; set; }

    [Display(Name = "Height (cm)")]
    public decimal? Height { get; set; }
}

/// <summary>
/// Amendment form for one note type after finalize.
/// </summary>
public class AmendNoteViewModel
{
    public long ConsultationId { get; set; }
    public string NoteType { get; set; } = string.Empty;

    // The version the form was opened on (hidden field). Protects against overwriting someone else's amendment.
    public long? BaseNoteId { get; set; }

    // Current (Final) text, shown read-only for comparison.
    public string? CurrentContent { get; set; }
    public int CurrentVersion { get; set; }

    public string PatientName { get; set; } = string.Empty;
    public DateTime ConsultationDate { get; set; }

    [Required(ErrorMessage = "Write the corrected text.")]
    [Display(Name = "Corrected text")]
    public string NewContent { get; set; } = string.Empty;

    [Required(ErrorMessage = "Reason is required.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Reason must be 5 to 300 characters.")]
    [Display(Name = "Reason for amendment")]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Patient history search + timeline.
/// </summary>
public class PatientHistoryViewModel
{
    public string? Search { get; set; }
    public List<Patient> Matches { get; set; } = new();
    public PatientHistory? History { get; set; }

    // Back link to the consultation the user came from (optional).
    public long? FromConsultationId { get; set; }

    // All prescriptions of the patient (Task 9), shown under their visit.
    public List<Prescription> Prescriptions { get; set; } = new();

    // Drug allergies of the patient (Task 9), shown at the top.
    public List<KnownAllergy> Allergies { get; set; } = new();
}
