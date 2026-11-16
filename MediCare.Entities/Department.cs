namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Department in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Department
{
    public int DepartmentId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
