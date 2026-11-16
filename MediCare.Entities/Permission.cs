namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Permission in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Permission
{
    public int PermissionId { get; set; }
    public string PermissionName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? Description { get; set; }
}
