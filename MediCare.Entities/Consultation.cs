namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Consultation in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Consultation
{
    public long ConsultationId { get; set; }
    public long AppointmentId { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? FollowUpDate { get; set; }
    public DateTime CreatedAt { get; set; }
}
