using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Department in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Department
{
    [Key]
    public int DepartmentId { get; set; }
    [Required]
    [StringLength(20)]
    public string DepartmentCode { get; set; } = string.Empty;
    [Required]
    [StringLength(150)]
    public string DepartmentName { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    public virtual ICollection<BranchDepartment> BranchDepartments { get; set; } = new List<BranchDepartment>();

    public virtual ICollection<DepartmentSpecialty> DepartmentSpecialties { get; set; } = new List<DepartmentSpecialty>();
}
