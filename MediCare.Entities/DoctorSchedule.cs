namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.DoctorSchedule in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class DoctorSchedule
{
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
}
