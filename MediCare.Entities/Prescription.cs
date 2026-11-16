namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Prescription in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Prescription
{
    public long PrescriptionId { get; set; }
    public long ConsultationId { get; set; }
    public int DoctorId { get; set; }
    public int PatientId { get; set; }
    public string PrescriptionNo { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? ValidUntil { get; set; }
    public DateTime? FinalizedAt { get; set; }
}
