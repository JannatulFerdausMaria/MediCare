namespace MediCare.Framework
{
    /// <summary>
    /// AppointmentWaitlist.Status (FR-18, BR-04).
    /// Flow:
    ///   Waiting -> Notified (a free slot is held for this patient) -> Booked / Declined / Expired
    ///   Waiting -> Cancelled (left the list) / Expired (dates are over) / Booked (booked a slot by themselves)
    /// </summary>
    public static class WaitlistStatus
    {
        public const string Waiting = "Waiting";
        public const string Notified = "Notified";
        public const string Booked = "Booked";
        public const string Declined = "Declined";
        public const string Expired = "Expired";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Waiting, Notified, Booked, Declined, Expired, Cancelled };

        // Still on the list.
        public static readonly string[] Open = { Waiting, Notified };

        public static string Label(string status) => status switch
        {
            Notified => "Slot offered",
            Expired => "Expired (no answer / dates over)",
            _ => status
        };

        public static string Badge(string status) => status switch
        {
            Waiting => "bg-warning text-dark",
            Notified => "bg-info text-dark",
            Booked => "bg-success",
            Declined => "bg-danger",
            _ => "bg-secondary"
        };
    }

    /// <summary>
    /// Waitlist limits. The changeable values are in System Settings.
    /// </summary>
    public static class WaitlistRules
    {
        // BR-04: a free slot is held this long for the offered patient (default of the setting).
        public const int ResponseMinutes = 15;

        // Longest date range of one request.
        public const int MaxRangeDays = 14;

        // Open requests one patient can have at the same time.
        public const int MaxOpenPerPatient = 5;

        // First words of the appointment history row of an offer. The number links the offer to its waitlist row.
        public const string OfferReason = "Waitlist offer";

        public static string OfferReasonFor(long waitlistId) => $"{OfferReason} #{waitlistId}:";
    }

    /// <summary>
    /// Alternative slot suggestion (FR-20, BR-06). Lower score = better slot.
    /// Score = hours away from the wanted time + the points below.
    /// </summary>
    public static class AlternativeSlotRules
    {
        public const double SameDoctorOtherBranch = 6;
        public const double OtherDoctorSameBranch = 24;     // same department, same branch
        public const double OtherDoctorOtherBranch = 48;    // same department, another branch
        public const double BusyDoctor = 24;                // the doctor's day is almost full

        public const int DefaultBusyPercent = 80;

        public const int DaysBefore = 1;
        public const int DaysAfter = 7;

        public const int MaxResults = 6;
        public const int MaxPerDoctor = 3;      // so other doctors are shown too
        public const int MaxDoctors = 12;       // most doctor assignments checked for one request
    }
}
