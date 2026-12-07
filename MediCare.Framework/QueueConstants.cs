namespace MediCare.Framework
{
    /// <summary>
    /// Allowed values for QueueToken.Status.
    /// Flow:
    ///   Waiting -> Called -> Completed
    ///   Called  -> Skipped (patient did not come) -> Called again (Recall)
    ///   Waiting / Skipped -> Cancelled (reception only)
    /// </summary>
    public static class QueueStatus
    {
        public const string Waiting = "Waiting";
        public const string Called = "Called";
        public const string Completed = "Completed";
        public const string Skipped = "Skipped";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Waiting, Called, Completed, Skipped, Cancelled };

        // A token in one of these statuses is still "open" (patient is in the queue).
        public static readonly string[] Open = { Waiting, Called, Skipped };
    }

    /// <summary>
    /// Allowed values for QueueToken.Priority. Urgent tokens are called before Normal ones.
    /// </summary>
    public static class QueuePriority
    {
        public const string Normal = "Normal";
        public const string Urgent = "Urgent";

        public static readonly string[] All = { Normal, Urgent };
    }

    /// <summary>
    /// Queue screen settings. Change here to change the whole module.
    /// </summary>
    public static class QueueRules
    {
        // The waiting-room display reloads itself every N seconds.
        public const int DisplayRefreshSeconds = 15;

        // The doctor / nurse queue screen reloads itself every N seconds.
        public const int QueueRefreshSeconds = 30;

        // How many "next" token numbers the display shows per doctor.
        public const int DisplayNextCount = 3;
    }
}
