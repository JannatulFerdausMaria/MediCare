using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.NotificationDelivery in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class NotificationDelivery
{
    [Key]
    public long NotificationDeliveryId { get; set; }
    public long NotificationId { get; set; }
    public short AttemptNo { get; set; }
    [StringLength(100)]
    public string? ProviderName { get; set; }
    [StringLength(2000)]
    public string? ProviderResponse { get; set; }
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime AttemptedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(NotificationId))]
    public virtual Notification Notification { get; set; } = null!;
}
