namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.ClinicalNote in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class ClinicalNote
{
    public long ClinicalNoteId { get; set; }
    public long ConsultationId { get; set; }
    public string AuthorUserId { get; set; } = string.Empty;
    public long? PreviousVersionId { get; set; }
    public string NoteType { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int VersionNumber { get; set; }
    public bool IsAiDraft { get; set; }
    public string ApprovalStatus { get; set; } = string.Empty;
    public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
