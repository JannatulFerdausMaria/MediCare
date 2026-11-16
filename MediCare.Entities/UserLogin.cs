namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserLogin in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserLogin
{
    public string LoginProvider { get; set; } = string.Empty;
    public string ProviderKey { get; set; } = string.Empty;
    public string? ProviderDisplayName { get; set; }
    public string UserId { get; set; } = string.Empty;
}
