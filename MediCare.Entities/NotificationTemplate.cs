namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.NotificationTemplate in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class NotificationTemplate
{
    public int NotificationTemplateId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime UpdatedAt { get; set; }
}
