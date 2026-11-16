namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Role in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Role
{
    public string Id { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string NormalizedName { get; set; } = string.Empty;
    public string ConcurrencyStamp { get; set; } = string.Empty;
}
