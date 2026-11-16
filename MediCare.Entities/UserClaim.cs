namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserClaim in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserClaim
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? ClaimType { get; set; }
    public string? ClaimValue { get; set; }
}
