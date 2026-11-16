namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.DoctorSpecialty in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class DoctorSpecialty
{
    public int DoctorId { get; set; }
    public int SpecialtyId { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime AssignedAt { get; set; }
}
