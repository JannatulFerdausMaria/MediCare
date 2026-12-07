using MediCare.Entities;

namespace MediCare.Facade.Models;

/// <summary>
/// Result of a prescription action (start, add item, finalize, revise ...).
/// Success = false means nothing was saved. NeedsConfirm = true means only warnings stopped it:
/// show Warnings and let the doctor press "Continue anyway" (confirm = true).
/// </summary>
public class PrescriptionResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public string? Message { get; private set; }
    public Prescription? Prescription { get; private set; }
    public bool NeedsConfirm { get; private set; }
    public List<string> Warnings { get; private set; } = new();

    public static PrescriptionResult Ok(Prescription prescription, string? message = null)
        => new() { Success = true, Prescription = prescription, Message = message };

    public static PrescriptionResult Fail(string error) => new() { Success = false, Error = error };

    public static PrescriptionResult Confirm(List<string> warnings) => new()
    {
        Success = false,
        NeedsConfirm = true,
        Warnings = warnings,
        Error = "Please check the warnings below."
    };
}

/// <summary>
/// One medicine line typed by the doctor.
/// </summary>
public class PrescriptionItemInput
{
    public string MedicineName { get; set; } = string.Empty;
    public string? Strength { get; set; }
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    public decimal? Quantity { get; set; }       // empty = calculated from dose x frequency x days
    public string? Instructions { get; set; }
}

/// <summary>
/// A drug allergy written in a consultation of this patient (ClinicalNote of type Allergies).
/// </summary>
public class KnownAllergy
{
    public string Text { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; }
    public long ConsultationId { get; set; }
}

/// <summary>
/// Everything the prescription screen and the print page need.
/// </summary>
public class PrescriptionDetails
{
    public Prescription Prescription { get; set; } = null!;

    // Separate allergies from all consultations of the patient, e.g. "Penicillin", "Sulfa".
    public List<string> Allergies { get; set; } = new();

    // Allergy notes as written (with date), for the header.
    public List<KnownAllergy> AllergyNotes { get; set; } = new();

    // Warnings for the current items (allergy, duplicate, same group). Re-checked on every load.
    public List<string> Warnings { get; set; } = new();

    // Other prescriptions of the patient that are still valid (for the duplicate check box).
    public List<Prescription> ActiveElsewhere { get; set; } = new();

    // Who cancelled it and why (only for Cancelled).
    public string? CancelReason { get; set; }

    public Consultation Consultation => Prescription.Consultation;

    public string BranchName => Consultation?.Appointment?.ScheduleSlot?.DoctorBranchDepartment?.BranchDepartment?.Branch?.BranchName ?? "";
    public string BranchAddress
    {
        get
        {
            var b = Consultation?.Appointment?.ScheduleSlot?.DoctorBranchDepartment?.BranchDepartment?.Branch;
            return b is null ? "" : $"{b.AddressLine}, {b.City}";
        }
    }
    public string BranchPhone => Consultation?.Appointment?.ScheduleSlot?.DoctorBranchDepartment?.BranchDepartment?.Branch?.Phone ?? "";
    // Current text of one consultation note (Diagnosis, ChiefComplaint, Plan ...), or null.
    public string? Note(string noteType) => Consultation?.ClinicalNotes
        .Where(n => n.NoteType == noteType && n.ApprovalStatus != MediCare.Framework.ClinicalNoteStatus.Superseded)
        .OrderByDescending(n => n.VersionNumber)
        .FirstOrDefault()?.Content;

    // Last vitals of the consultation (for the print page), or null.
    public VitalSign? LastVitals => Consultation?.VitalSigns.OrderByDescending(v => v.RecordedAt).FirstOrDefault();

    public string DepartmentName => Consultation?.Appointment?.ScheduleSlot?.DoctorBranchDepartment?.BranchDepartment?.Department?.DepartmentName ?? "";
}
