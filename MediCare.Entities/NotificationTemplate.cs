using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.NotificationTemplate in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class NotificationTemplate
{
    [Key]
    public int NotificationTemplateId { get; set; }
    [Required]
    [StringLength(50)]
    public string TemplateCode { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Channel { get; set; } = string.Empty;
    [StringLength(250)]
    public string? Subject { get; set; }
    [Required]
    public string Body { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
