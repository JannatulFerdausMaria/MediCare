namespace MediCare.Framework
{
    /// <summary>
    /// Reports & Analytics rules (Task 13, FR-56, FR-57, BR-29).
    ///  Revenue      = finalized invoices (Unpaid / PartiallyPaid / Paid), by the day they were finalized.
    ///  Collections  = Successful payments, by the day the money was received.
    ///  Refunds      = Completed refunds, by the day they were approved (shown separately).
    ///  Discounts    = discount on the finalized invoices (shown separately).
    ///  Outstanding  = Total - successful payments + completed refunds (same as the invoice screen, BR-19),
    ///                 for every finalized invoice up to the "To" date.
    /// </summary>
    public static class ReportRules
    {
        // Default period when the page opens: the last 30 days (today included).
        public const int DefaultDays = 30;

        // Longest period one report can show (keeps the queries fast).
        public const int MaxDays = 366;

        // How many rows the "top" lists and the on-screen tables show.
        public const int TopCount = 10;

        // Biggest CSV / PDF export (rows).
        public const int MaxExportRows = 5000;

        // An appointment still "Confirmed" after its day has passed was not attended. Counted as no-show.
        public static bool IsMissed(string status, DateTime slotDate, DateTime today) =>
            status == AppointmentStatus.NoShow ||
            (status == AppointmentStatus.Confirmed && slotDate.Date < today.Date);

        public const string Currency = "BDT";
    }

    /// <summary>
    /// The reports that can be exported (CSV / PDF). The value is used in the URL: ?report=branch
    /// </summary>
    public static class ReportType
    {
        public const string Branch = "branch";             // branch-wise summary
        public const string Department = "department";     // department-wise
        public const string Doctor = "doctor";             // doctor-wise
        public const string Daily = "daily";               // day by day
        public const string Appointments = "appointments"; // every appointment (list)
        public const string Invoices = "invoices";         // every finalized invoice (revenue + outstanding)
        public const string Payments = "payments";         // every successful payment and completed refund
        public const string Feedback = "feedback";         // patient feedback list

        public static readonly string[] All = { Branch, Department, Doctor, Daily, Appointments, Invoices, Payments, Feedback };

        public static string Title(string report) => report switch
        {
            Branch => "Branch-wise Summary",
            Department => "Department-wise Summary",
            Doctor => "Doctor-wise Summary",
            Daily => "Day-by-day Summary",
            Appointments => "Appointment List",
            Invoices => "Revenue & Outstanding (Finalized Invoices)",
            Payments => "Collections & Refunds",
            Feedback => "Patient Feedback",
            _ => "Report"
        };
    }

    public static class ExportFormat
    {
        public const string Csv = "csv";
        public const string Pdf = "pdf";
    }

    /// <summary>
    /// Patient feedback after a completed appointment (FR-60). Saved in the Feedback table.
    /// </summary>
    public static class FeedbackRules
    {
        public const int MinRating = 1;
        public const int MaxRating = 5;
        public const int MaxCommentLength = 1000;

        // Feedback can be given this many days after the visit.
        public const int AllowedDays = 30;

        // A rating at or below this is a complaint (shown in red on the report).
        public const int LowRating = 2;
    }

    /// <summary>
    /// Feedback.Category values (max 100 characters).
    /// </summary>
    public static class FeedbackCategory
    {
        public const string Doctor = "Doctor";
        public const string WaitingTime = "WaitingTime";
        public const string Staff = "Staff";
        public const string Cleanliness = "Cleanliness";
        public const string Billing = "Billing";
        public const string Booking = "Booking";
        public const string Other = "Other";

        public static readonly string[] All = { Doctor, WaitingTime, Staff, Cleanliness, Billing, Booking, Other };

        public static string Label(string? category) => category switch
        {
            Doctor => "Doctor / treatment",
            WaitingTime => "Waiting time",
            Staff => "Reception & staff",
            Cleanliness => "Cleanliness",
            Billing => "Billing & payment",
            Booking => "Online booking",
            null or "" => "Not given",
            _ => category
        };
    }

    /// <summary>
    /// AuditLog.Action values written by the reports module (BR-30: exports are logged).
    /// </summary>
    public static class ReportAudit
    {
        public const string Exported = "ReportExported";
        public const string BranchGiven = "ReportBranchGiven";
        public const string BranchRemoved = "ReportBranchRemoved";
        public const string FeedbackGiven = "FeedbackGiven";
    }
}
