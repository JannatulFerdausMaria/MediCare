namespace MediCare.Framework
{
    /// <summary>
    /// Task 25: what a day of the week can be on the Branch Hours screen.
    /// NotSet = no row in BranchWorkingHour = no limit for doctor schedules on that day.
    /// </summary>
    public static class BranchDayStatus
    {
        public const string NotSet = "NotSet";
        public const string Open = "Open";
        public const string Closed = "Closed";

        public static readonly string[] All = { NotSet, Open, Closed };
    }

    /// <summary>
    /// Task 25 (FR-04): rules for branch working hours and holidays.
    /// </summary>
    public static class BranchTimeRules
    {
        // A holiday can be added for at most this many days at once (Eid, summer vacation ...).
        public const int MaxHolidayDays = 31;

        public static readonly TimeSpan DefaultOpening = new(9, 0, 0);
        public static readonly TimeSpan DefaultClosing = new(17, 0, 0);

        // Week starts on Saturday (Bangladesh): Sat, Sun, Mon ... Fri.
        public static int WeekOrder(byte dayOfWeek) => (dayOfWeek + 1) % 7;

        public static readonly byte[] WeekDays = { 6, 0, 1, 2, 3, 4, 5 };

        /// <summary>
        /// Why a time range does not fit in the branch hours of its day. null = it fits.
        /// </summary>
        public static string? BlockReason(bool isClosed, TimeSpan opening, TimeSpan closing, TimeSpan start, TimeSpan end)
        {
            if (isClosed)
            {
                return "Branch is closed on this day";
            }

            return start < opening || end > closing
                ? $"Outside branch hours ({FormatTime(opening)} - {FormatTime(closing)})"
                : null;
        }

        public static string FormatTime(TimeSpan time) => DateTime.Today.Add(time).ToString("hh:mm tt");
    }
}
