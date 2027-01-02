using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Facade.Models;

/// <summary>
/// One waitlist row for the screens (Task 26).
/// </summary>
public class WaitlistItem
{
    public AppointmentWaitlist Entry { get; set; } = null!;

    // One of MediCare.Framework.WaitlistStatus (the table can hold a different word, see WaitlistStatusMap).
    public string Status { get; set; } = string.Empty;

    // Place in the line for this doctor (1 = next). 0 = not waiting.
    public int Position { get; set; }

    // The slot held for the patient (only while Status = Notified).
    public Appointment? Offer { get; set; }

    public bool HasOpenOffer => Status == WaitlistStatus.Notified && Offer is not null &&
                                Offer.Status == AppointmentStatus.Pending &&
                                (!Offer.ExpiresAt.HasValue || Offer.ExpiresAt > DateTime.Now);
}

/// <summary>
/// Answer of join / leave / decline. Success = false means nothing was saved.
/// </summary>
public class WaitlistResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }

    public static WaitlistResult Ok() => new() { Success = true };
    public static WaitlistResult Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>
/// One suggested time (FR-20, BR-06). Score: lower = better.
/// </summary>
public class AlternativeSlot
{
    public int AssignmentId { get; set; }
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public decimal Fee { get; set; }
    public BookableSlot Slot { get; set; } = null!;

    public bool SameDoctor { get; set; }
    public bool SameBranch { get; set; }

    // How full the doctor's day is (0-100).
    public int DayLoadPercent { get; set; }
    public bool IsBusyDay { get; set; }

    public double Score { get; set; }

    public DateTime StartsAt => Slot.Date.Date.Add(Slot.StartTime);
}
