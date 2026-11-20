using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.DoctorSchedule in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class DoctorSchedule
{
    [Key]
    public int DoctorScheduleId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    public byte DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public short SlotDurationMinutes { get; set; }
    public short Capacity { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(DoctorBranchDepartmentId))]
    public virtual DoctorBranchDepartment DoctorBranchDepartment { get; set; } = null!;
}
