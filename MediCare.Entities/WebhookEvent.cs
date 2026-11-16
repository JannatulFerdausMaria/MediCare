namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.WebhookEvent in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class WebhookEvent
{
    public long WebhookEventId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string ProcessingStatus { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
