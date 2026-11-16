namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserToken in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserToken
{
    public string UserId { get; set; } = string.Empty;
    public string LoginProvider { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Value { get; set; }
}
