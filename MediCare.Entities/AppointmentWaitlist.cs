using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.AppointmentWaitlist in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class AppointmentWaitlist
{
    [Key]
    public long AppointmentWaitlistId { get; set; }
    public int PatientId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    public DateTime PreferredDateFrom { get; set; }
    public DateTime PreferredDateTo { get; set; }
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime? NotifiedAt { get; set; }
    public DateTime? ResponseDeadline { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(DoctorBranchDepartmentId))]
    public virtual DoctorBranchDepartment DoctorBranchDepartment { get; set; } = null!;

    [ForeignKey(nameof(PatientId))]
    public virtual Patient Patient { get; set; } = null!;
}
