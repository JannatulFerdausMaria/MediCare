namespace MediCare.Facade.Models;

/// <summary>
/// One real slot (saved in the ScheduleSlot table) with how many places are left.
/// </summary>
public class BookableSlot
{
    public long ScheduleSlotId { get; set; }
    public DateTime Date { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public short Capacity { get; set; }
    public int Booked { get; set; }
    public bool IsBlocked { get; set; }
    public string? BlockReason { get; set; }
    public bool IsPast { get; set; }

    public int Remaining => Math.Max(0, Capacity - Booked);
    public bool CanBook => !IsBlocked && !IsPast && Remaining > 0;
}
