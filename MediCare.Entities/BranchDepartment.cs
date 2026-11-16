namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.BranchDepartment in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class BranchDepartment
{
    public int BranchDepartmentId { get; set; }
    public int BranchId { get; set; }
    public int DepartmentId { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
