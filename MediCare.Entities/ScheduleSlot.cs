using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.ScheduleSlot in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class ScheduleSlot
{
    [Key]
    public long ScheduleSlotId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    public DateTime SlotDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public short Capacity { get; set; }
    public bool IsBlocked { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(DoctorBranchDepartmentId))]
    public virtual DoctorBranchDepartment DoctorBranchDepartment { get; set; } = null!;

    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
