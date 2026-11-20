using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.WebhookEvent in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class WebhookEvent
{
    [Key]
    public long WebhookEventId { get; set; }
    [Required]
    [StringLength(100)]
    public string ProviderName { get; set; } = string.Empty;
    [Required]
    [StringLength(200)]
    public string EventId { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string EventType { get; set; } = string.Empty;
    [Required]
    public string Payload { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string ProcessingStatus { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
