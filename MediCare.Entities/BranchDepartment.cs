
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.BranchDepartment in MediCareDB.
/// Represents the assignment of a department to a branch.
/// </summary>
public class BranchDepartment
{
    [Key]
    public int BranchDepartmentId { get; set; }

    [Required]
    public int BranchId { get; set; }

    [Required]
    public int DepartmentId { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    // Navigation property for the related branch.
    [ForeignKey(nameof(BranchId))]
    public virtual Branch? Branch { get; set; }

    // Navigation property for the related department.
    [ForeignKey(nameof(DepartmentId))]
    public virtual Department? Department { get; set; }

    // Navigation property for doctor assignments.
    public virtual ICollection<DoctorBranchDepartment>
        DoctorBranchDepartments
    { get; set; }
        = new List<DoctorBranchDepartment>();
}
