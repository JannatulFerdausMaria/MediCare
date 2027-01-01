using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Facade.Models;

/// <summary>Task 25: one day of a branch's week.</summary>
public class BranchDayHours
{
    public byte DayOfWeek { get; set; }
    public string Status { get; set; } = BranchDayStatus.NotSet;
    public TimeSpan? OpeningTime { get; set; }
    public TimeSpan? ClosingTime { get; set; }

    public string DayName => ((DayOfWeek)DayOfWeek).ToString();
}

/// <summary>Task 25: what the "Add holiday" form sends.</summary>
public class BranchHolidayInput
{
    public List<int> BranchIds { get; set; } = new();
    public string HolidayName { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string? Description { get; set; }
}

/// <summary>Task 25: one line of the holiday list.</summary>
public class BranchHolidayRow
{
    public BranchHoliday Holiday { get; set; } = null!;

    // Pending / Confirmed appointments still booked on that day: staff should move or cancel them.
    public int BookedAppointments { get; set; }
}

/// <summary>Task 25: result of saving hours or holidays.</summary>
public class BranchTimeResult
{
    public bool Success { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public List<string> Errors { get; private set; } = new();

    // Booked appointments that fall in the closed time.
    public List<Appointment> Affected { get; private set; } = new();

    // Nothing was saved yet: show the appointments and ask "save anyway?".
    public bool NeedsConfirm { get; private set; }

    public static BranchTimeResult Ok(string message, List<Appointment>? affected = null) =>
        new() { Success = true, Message = message, Affected = affected ?? new() };

    public static BranchTimeResult Fail(params string[] errors) => new() { Errors = errors.ToList() };

    public static BranchTimeResult NeedConfirm(List<Appointment> affected) =>
        new() { NeedsConfirm = true, Affected = affected };
}
