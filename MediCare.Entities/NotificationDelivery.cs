namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.NotificationDelivery in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class NotificationDelivery
{
    public long NotificationDeliveryId { get; set; }
    public long NotificationId { get; set; }
    public short AttemptNo { get; set; }
    public string? ProviderName { get; set; }
    public string? ProviderResponse { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime AttemptedAt { get; set; }
}
