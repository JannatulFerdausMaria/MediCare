namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.ScheduleSlot in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class ScheduleSlot
{
    public long ScheduleSlotId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    public DateTime SlotDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public short Capacity { get; set; }
    public bool IsBlocked { get; set; }
    public DateTime CreatedAt { get; set; }
}
