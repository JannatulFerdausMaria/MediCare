using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.AuditLog in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class AuditLog
{
    [Key]
    public long AuditLogId { get; set; }
    [StringLength(450)]
    public string? UserId { get; set; }
    [Required]
    [StringLength(100)]
    public string Action { get; set; } = string.Empty;
    [Required]
    [StringLength(150)]
    public string EntityName { get; set; } = string.Empty;
    [StringLength(150)]
    public string? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    [StringLength(45)]
    public string? IPAddress { get; set; }
    [StringLength(500)]
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; }
}
