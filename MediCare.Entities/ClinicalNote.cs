using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.ClinicalNote in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class ClinicalNote
{
    [Key]
    public long ClinicalNoteId { get; set; }
    public long ConsultationId { get; set; }
    [Required]
    [StringLength(450)]
    public string AuthorUserId { get; set; } = string.Empty;
    public long? PreviousVersionId { get; set; }
    [Required]
    [StringLength(30)]
    public string NoteType { get; set; } = string.Empty;
    [Required]
    public string Content { get; set; } = string.Empty;
    public int VersionNumber { get; set; }
    public bool IsAiDraft { get; set; }
    [Required]
    [StringLength(20)]
    public string ApprovalStatus { get; set; } = string.Empty;
    [StringLength(450)]
    public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(ApprovedByUserId))]
    public virtual ApplicationUser? ApprovedByUser { get; set; }

    [ForeignKey(nameof(AuthorUserId))]
    public virtual ApplicationUser AuthorUser { get; set; } = null!;

    [ForeignKey(nameof(ConsultationId))]
    public virtual Consultation Consultation { get; set; } = null!;

    [ForeignKey(nameof(PreviousVersionId))]
    public virtual ClinicalNote? PreviousVersion { get; set; }

    public virtual ICollection<ClinicalNote> ClinicalNotes { get; set; } = new List<ClinicalNote>();
}
