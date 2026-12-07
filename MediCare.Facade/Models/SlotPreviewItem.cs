namespace MediCare.Facade.Models;

/// <summary>
/// One time slot calculated from a doctor's weekly schedule.
/// Used only for preview. Nothing is saved to the ScheduleSlot table here.
/// </summary>
public class SlotPreviewItem
{
    public DateTime Date { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public short Capacity { get; set; }
    public bool IsBlocked { get; set; }

    // Why the slot is blocked (branch holiday, doctor leave). Null when available.
    public string? BlockReason { get; set; }
}
