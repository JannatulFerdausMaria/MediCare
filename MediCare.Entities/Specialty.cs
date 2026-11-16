namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Specialty in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Specialty
{
    public int SpecialtyId { get; set; }
    public string SpecialtyCode { get; set; } = string.Empty;
    public string SpecialtyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
