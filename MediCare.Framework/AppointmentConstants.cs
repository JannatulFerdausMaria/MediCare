namespace MediCare.Framework
{
    /// <summary>
    /// Allowed values for Appointment.Status.
    /// Flow:
    ///   Pending (slot held for a few minutes) -> Confirmed / Expired / Cancelled
    ///   Confirmed -> Cancelled / Completed / NoShow
    /// </summary>
    public static class AppointmentStatus
    {
        public const string Pending = "Pending";
        public const string Confirmed = "Confirmed";
        public const string Cancelled = "Cancelled";
        public const string Expired = "Expired";
        public const string Completed = "Completed";
        public const string NoShow = "NoShow";

        public static readonly string[] All = { Pending, Confirmed, Cancelled, Expired, Completed, NoShow };

        // Statuses that still hold a place in the slot.
        public static readonly string[] Active = { Pending, Confirmed };
    }

    /// <summary>
    /// Allowed values for Appointment.BookingSource.
    /// </summary>
    public static class BookingSources
    {
        public const string Website = "Website";      // patient booked online
        public const string Reception = "Reception";  // receptionist/admin booked for the patient
        public const string WalkIn = "WalkIn";        // made by the system when a doctor opens a consultation for a walk-in token (Task 8)
    }

    /// <summary>
    /// Allowed values for Appointment.AppointmentType.
    /// </summary>
    public static class AppointmentTypes
    {
        public const string InPerson = "InPerson";

        // Visit record for a walk-in patient (no booking). Made when the doctor opens the consultation,
        // because Consultation.AppointmentId cannot be empty. IsSlotReserved = false, so it never uses a slot place.
        public const string WalkIn = "WalkIn";
    }

    /// <summary>
    /// Booking limits. Change here to change the whole module.
    /// </summary>
    public static class AppointmentRules
    {
        // A patient's online booking is held this long. Not confirmed in time = Expired.
        public const int HoldMinutes = 10;

        // How far ahead a patient can book.
        public const int MaxBookingDaysAhead = 30;

        // How many days of slots one page shows.
        public const int SlotPageDays = 7;

        // Task 27: defaults of the settings.
        public const int NoShowGraceMinutes = 30;     // BR-07
        public const int NoShowWarnCount = 2;
        public const int MaxPatientReschedules = 2;   // BR-03

        // No-shows older than this are not counted.
        public const int NoShowPeriodDays = 90;

        // First words of history rows that are counted later.
        public const string RescheduledReason = "Rescheduled from";
        public const string NoShowWaivedReason = "No-show waived:";
    }
}
