using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.ScheduleException in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class ScheduleException
{
    [Key]
    public int ScheduleExceptionId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    [Required]
    [StringLength(20)]
    public string ExceptionType { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    [StringLength(450)]
    public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(ApprovedByUserId))]
    public virtual ApplicationUser? ApprovedByUser { get; set; }

    [ForeignKey(nameof(DoctorBranchDepartmentId))]
    public virtual DoctorBranchDepartment DoctorBranchDepartment { get; set; } = null!;
}
