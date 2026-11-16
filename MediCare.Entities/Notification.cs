namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Notification in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Notification
{
    public long NotificationId { get; set; }
    public int? NotificationTemplateId { get; set; }
    public string? UserId { get; set; }
    public int? PatientId { get; set; }
    public string NotificationType { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string Payload { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
