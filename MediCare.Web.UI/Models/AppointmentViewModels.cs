using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Book / Reschedule page: choose patient (staff only), doctor, then a slot.
/// </summary>
public class AppointmentBookViewModel
{
    // Staff booking: patient search and the chosen patient.
    public string? Search { get; set; }
    public List<Patient> PatientMatches { get; set; } = new();
    public Patient? Patient { get; set; }

    // Doctor assignment and date range.
    public int? AssignmentId { get; set; }
    public string? AssignmentName { get; set; }
    public DateTime FromDate { get; set; } = DateTime.Today;

    // Reschedule: the appointment being moved.
    public Appointment? Appointment { get; set; }

    public SlotGridViewModel Grid { get; set; } = new();

    // Public website: the time the patient picked before logging in.
    public BookableSlot? SelectedSlot { get; set; }
    public bool SelectedSlotGone { get; set; }

    // Task 26: the wanted time is full. Other free times + waitlist.
    public SlotAlternativesViewModel? Alternatives { get; set; }
}

/// <summary>
/// The slot buttons. Each available slot is a small POST form to ActionUrl.
/// </summary>
public class SlotGridViewModel
{
    public List<BookableSlot> Slots { get; set; } = new();
    public string ActionUrl { get; set; } = string.Empty;
    public string ConfirmText { get; set; } = "Book this slot?";

    // Extra hidden fields sent with the slot id (for example patientId).
    public Dictionary<string, string> Hidden { get; set; } = new();

    // Slot to highlight (the current one when rescheduling).
    public long? CurrentSlotId { get; set; }

    // Slot the patient picked on the public website (shown with a ring).
    public long? SelectedSlotId { get; set; }

    // Task 26: a full slot becomes a link to this address ({0} = slot id). null = plain grey text.
    public string? FullSlotUrl { get; set; }
}
