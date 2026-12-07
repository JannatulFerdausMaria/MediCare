using MediCare.Entities;

namespace MediCare.Facade.Models;

/// <summary>
/// Result of a consultation action (open, save notes, vitals, finalize, amend).
/// Success = false means nothing was saved; Error tells the user why.
/// </summary>
public class ConsultationResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public string? Message { get; private set; }
    public Consultation? Consultation { get; private set; }

    public static ConsultationResult Ok(Consultation consultation, string? message = null)
        => new() { Success = true, Consultation = consultation, Message = message };

    public static ConsultationResult Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>
/// Vitals typed by the nurse / doctor. Empty = not measured.
/// </summary>
public class VitalInput
{
    public string? BloodPressure { get; set; }   // "120/80"
    public decimal? Pulse { get; set; }
    public decimal? Temperature { get; set; }    // Fahrenheit
    public decimal? SpO2 { get; set; }
    public decimal? Weight { get; set; }         // kg
    public decimal? Height { get; set; }         // cm
}

/// <summary>
/// Everything one consultation screen (or one timeline entry) needs.
/// </summary>
public class ConsultationDetails
{
    public Consultation Consultation { get; set; } = null!;

    // The queue token the consultation was opened from (null for old data).
    public QueueToken? Token { get; set; }

    public bool IsWalkIn => Consultation.Appointment?.AppointmentType == "WalkIn";

    public int? DoctorBranchDepartmentId => Consultation.Appointment?.ScheduleSlot?.DoctorBranchDepartmentId;

    public string BranchName => Consultation.Appointment?.ScheduleSlot?.DoctorBranchDepartment?.BranchDepartment?.Branch?.BranchName ?? "";
    public string DepartmentName => Consultation.Appointment?.ScheduleSlot?.DoctorBranchDepartment?.BranchDepartment?.Department?.DepartmentName ?? "";

    // NoteType -> current note (Draft while InProgress, Final after). Missing type = not written.
    public Dictionary<string, ClinicalNote> Current { get; set; } = new();

    // NoteType -> all versions, newest first (only when there is more than one).
    public Dictionary<string, List<ClinicalNote>> Versions { get; set; } = new();

    // ClinicalNoteId of an amended version -> amendment reason.
    public Dictionary<long, string> AmendReasons { get; set; } = new();

    // Vitals, newest first.
    public List<VitalSign> Vitals { get; set; } = new();

    public bool IsAmended => Versions.Values.Any(v => v.Count > 1);
}

/// <summary>
/// Patient history timeline (FR-30).
/// </summary>
public class PatientHistory
{
    public Patient Patient { get; set; } = null!;
    public List<ConsultationDetails> Visits { get; set; } = new();
}
