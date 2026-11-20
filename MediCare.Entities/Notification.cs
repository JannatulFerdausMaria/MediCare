using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Notification in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Notification
{
    [Key]
    public long NotificationId { get; set; }
    public int? NotificationTemplateId { get; set; }
    [StringLength(450)]
    public string? UserId { get; set; }
    public int? PatientId { get; set; }
    [Required]
    [StringLength(50)]
    public string NotificationType { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Channel { get; set; } = string.Empty;
    [Required]
    [StringLength(250)]
    public string Recipient { get; set; } = string.Empty;
    [StringLength(250)]
    public string? Subject { get; set; }
    [Required]
    public string Payload { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(PatientId))]
    public virtual Patient? Patient { get; set; }

    [ForeignKey(nameof(NotificationTemplateId))]
    public virtual NotificationTemplate? NotificationTemplate { get; set; }

    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser? User { get; set; }

    public virtual ICollection<NotificationDelivery> NotificationDeliveries { get; set; } = new List<NotificationDelivery>();
}
