namespace MediCare.Framework
{
    /// <summary>
    /// Allowed values for ScheduleException.ExceptionType.
    /// </summary>
    public static class ScheduleExceptionTypes
    {
        // Doctor is not available for the whole day(s).
        public const string FullDay = "FullDay";

        // Doctor is not available only between StartTime and EndTime.
        public const string PartialDay = "PartialDay";

        public static readonly string[] All = { FullDay, PartialDay };

        public static string DisplayName(string type) => type switch
        {
            FullDay => "Full day leave",
            PartialDay => "Partial day (time range)",
            _ => type
        };
    }

    /// <summary>
    /// Allowed values for ScheduleException.Status.
    /// Flow: Pending -> Approved / Rejected. Pending or Approved -> Cancelled.
    /// </summary>
    public static class ScheduleExceptionStatus
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Pending, Approved, Rejected, Cancelled };
    }

    /// <summary>
    /// Limits used when validating a doctor's weekly schedule.
    /// </summary>
    public static class ScheduleRules
    {
        public const int MinSlotMinutes = 5;
        public const int MaxSlotMinutes = 120;
        public const int MaxCapacityPerSlot = 50;
        public const int MaxPreviewDays = 31;
    }
}
