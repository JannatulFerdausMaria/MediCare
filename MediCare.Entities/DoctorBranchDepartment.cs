namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.DoctorBranchDepartment in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class DoctorBranchDepartment
{
    public int DoctorBranchDepartmentId { get; set; }
    public int DoctorId { get; set; }
    public int BranchDepartmentId { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? AssignedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
