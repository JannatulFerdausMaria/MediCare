namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Feedback in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Feedback
{
    public long FeedbackId { get; set; }
    public int PatientId { get; set; }
    public long? AppointmentId { get; set; }
    public byte Rating { get; set; }
    public string? Category { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}
