namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.RolePermission in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class RolePermission
{
    public string RoleId { get; set; } = string.Empty;
    public int PermissionId { get; set; }
    public int RolePermissionId { get; set; }
}
