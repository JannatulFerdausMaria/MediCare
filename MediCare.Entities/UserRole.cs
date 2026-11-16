namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserRole in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserRole
{
    public string UserId { get; set; } = string.Empty;
    public string RoleId { get; set; } = string.Empty;
}
