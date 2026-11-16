namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.SystemSetting in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class SystemSetting
{
    public int SystemSettingId { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string? SettingValue { get; set; }
    public string DataType { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEncrypted { get; set; }
    public bool IsActive { get; set; }
    public string? UpdatedByUserId { get; set; }
    public DateTime UpdatedAt { get; set; }
}
