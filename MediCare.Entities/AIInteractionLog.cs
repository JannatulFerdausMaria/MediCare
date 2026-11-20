using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.AIInteractionLog in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class AIInteractionLog
{
    [Key]
    public long AIInteractionLogId { get; set; }
    [StringLength(450)]
    public string? UserId { get; set; }
    public long? ConsultationId { get; set; }
    [Required]
    [StringLength(100)]
    public string UserRole { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string Purpose { get; set; } = string.Empty;
    public string? InputSummary { get; set; }
    public string? OutputContent { get; set; }
    [Required]
    [StringLength(20)]
    public string ApprovalStatus { get; set; } = string.Empty;
    [StringLength(450)]
    public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(ApprovedByUserId))]
    public virtual ApplicationUser? ApprovedByUser { get; set; }

    [ForeignKey(nameof(ConsultationId))]
    public virtual Consultation? Consultation { get; set; }
}
