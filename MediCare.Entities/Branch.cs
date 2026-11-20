using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Branch in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Branch
{
    [Key]
    public int BranchId { get; set; }
    [Required]
    [StringLength(20)]
    public string BranchCode { get; set; } = string.Empty;
    [Required]
    [StringLength(150)]
    public string BranchName { get; set; } = string.Empty;
    [Required]
    [StringLength(50)]
    public string BranchType { get; set; } = string.Empty;
    [Phone]
    [Required]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;
    [EmailAddress]
    [StringLength(150)]
    public string? Email { get; set; }
    [Required]
    [StringLength(250)]
    public string AddressLine { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string District { get; set; } = string.Empty;
    [StringLength(20)]
    public string? PostalCode { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    public virtual ICollection<BranchDepartment> BranchDepartments { get; set; } = new List<BranchDepartment>();

    public virtual ICollection<BranchHoliday> BranchHolidays { get; set; } = new List<BranchHoliday>();

    public virtual ICollection<BranchService> BranchServices { get; set; } = new List<BranchService>();

    public virtual ICollection<BranchWorkingHour> BranchWorkingHours { get; set; } = new List<BranchWorkingHour>();

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public virtual ICollection<UserBranch> UserBranches { get; set; } = new List<UserBranch>();
}
