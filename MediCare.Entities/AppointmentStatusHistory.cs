namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.AppointmentStatusHistory in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class AppointmentStatusHistory
{
    public long AppointmentStatusHistoryId { get; set; }
    public long AppointmentId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Reason { get; set; }
}
