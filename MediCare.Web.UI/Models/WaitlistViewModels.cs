using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Web.UI.Models;

/// <summary>
/// "This time is full" panel on the booking pages (Task 26): other free times + join the waitlist.
/// Used by the patient page and the staff page.
/// </summary>
public class SlotAlternativesViewModel
{
    public string DoctorName { get; set; } = string.Empty;
    public DateTime WantedAt { get; set; }
    public List<AlternativeSlot> Items { get; set; } = new();

    // Booking form of each suggested time.
    public string BookUrl { get; set; } = string.Empty;
    public string ConfirmText { get; set; } = "Book this time?";

    // Staff booking only.
    public int? PatientId { get; set; }

    // Join the waitlist.
    public int AssignmentId { get; set; }
    public bool WaitlistEnabled { get; set; }
    public bool DayIsFull { get; set; }          // the waitlist is only for a day without any free time
    public string JoinUrl { get; set; } = string.Empty;
    public DateTime LastDate { get; set; }
}

/// <summary>
/// Staff waitlist screen.
/// </summary>
public class WaitlistIndexViewModel
{
    public List<WaitlistItem> Items { get; set; } = new();
    public int? AssignmentId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int WaitingCount { get; set; }
    public int OfferedCount { get; set; }
    public bool Enabled { get; set; } = true;
    public int ResponseMinutes { get; set; } = WaitlistRules.ResponseMinutes;
}
