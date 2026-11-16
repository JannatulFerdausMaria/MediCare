namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.RoleClaim in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class RoleClaim
{
    public int Id { get; set; }
    public string RoleId { get; set; } = string.Empty;
    public string? ClaimType { get; set; }
    public string? ClaimValue { get; set; }
}
