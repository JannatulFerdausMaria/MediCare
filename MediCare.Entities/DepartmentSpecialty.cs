namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.DepartmentSpecialty in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class DepartmentSpecialty
{
    public int DepartmentId { get; set; }
    public int SpecialtyId { get; set; }
}
