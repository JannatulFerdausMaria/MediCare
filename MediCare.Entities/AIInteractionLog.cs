namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.AIInteractionLog in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class AIInteractionLog
{
    public long AIInteractionLogId { get; set; }
    public string? UserId { get; set; }
    public long? ConsultationId { get; set; }
    public string UserRole { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string? InputSummary { get; set; }
    public string? OutputContent { get; set; }
    public string ApprovalStatus { get; set; } = string.Empty;
    public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}
