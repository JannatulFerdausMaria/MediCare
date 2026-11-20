using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.BranchDepartment in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class BranchDepartment
{
    [Key]
    public int BranchDepartmentId { get; set; }
    public int BranchId { get; set; }
    public int DepartmentId { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(BranchId))]
    public virtual Branch Branch { get; set; } = null!;

    [ForeignKey(nameof(DepartmentId))]
    public virtual Department Department { get; set; } = null!;

    public virtual ICollection<DoctorBranchDepartment> DoctorBranchDepartments { get; set; } = new List<DoctorBranchDepartment>();
}
