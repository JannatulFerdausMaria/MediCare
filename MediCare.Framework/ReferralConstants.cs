namespace MediCare.Framework
{
    /// <summary>
    /// Allowed values for Referral.Status (max 20 characters). Task 17, FR-35.
    ///
    ///   Pending   - made by the referring doctor, waiting for the referred doctor / department.
    ///   Accepted  - the referred doctor took the patient. Records stay open until AccessExpiresAt.
    ///   Completed - the referred doctor finished the referral. Record access ends.
    ///   Declined  - the referred doctor said no (with a reason). Record access ends.
    ///   Cancelled - the referring doctor took it back while it was still Pending. Record access ends.
    ///   Expired   - AccessExpiresAt passed before it was completed (background job). Record access ends.
    /// </summary>
    public static class ReferralStatus
    {
        public const string Pending = "Pending";
        public const string Accepted = "Accepted";
        public const string Completed = "Completed";
        public const string Declined = "Declined";
        public const string Cancelled = "Cancelled";
        public const string Expired = "Expired";

        public static readonly string[] All = { Pending, Accepted, Completed, Declined, Cancelled, Expired };

        // Still running: the referred doctor can open the patient's records (until AccessExpiresAt).
        public static readonly string[] Open = { Pending, Accepted };

        public static bool IsOpen(string? status) => status is Pending or Accepted;

        public static string Badge(string? status) => status switch
        {
            Pending => "bg-warning text-dark",
            Accepted => "bg-primary",
            Completed => "bg-success",
            Declined => "bg-danger",
            Cancelled => "bg-secondary",
            Expired => "bg-dark",
            _ => "bg-light text-dark"
        };

        // Short text for the patient.
        public static string PatientText(string? status) => status switch
        {
            Pending => "Waiting for the doctor",
            Accepted => "Accepted - please book a visit",
            Completed => "Completed",
            Declined => "Declined - ask your doctor",
            Cancelled => "Cancelled",
            Expired => "Expired",
            _ => status ?? ""
        };
    }

    /// <summary>
    /// Fixed limits of the referral module. The changeable values are in System Settings
    /// (SettingKeys.ReferralAccessDays, SettingKeys.ReferralNotifyPatient).
    /// </summary>
    public static class ReferralRules
    {
        // REF-20261208-000001
        public const string NumberPrefix = "REF-";

        public const int MinReasonLength = 5;
        public const int MaxReasonLength = 1000;          // Referral.Reason is nvarchar(1000)
        public const int MaxSummaryLength = 4000;
        public const int MinDeclineReasonLength = 5;
        public const int MaxDeclineReasonLength = 300;

        // Record access of the referred doctor (default of the System Setting, and its upper limit).
        public const int DefaultAccessDays = 30;
        public const int MaxAccessDays = 180;

        // Rows on the list screens.
        public const int MaxListRows = 300;

        // How often the background job marks overdue referrals Expired.
        public const int ExpiryJobMinutes = 10;
    }

    /// <summary>
    /// AuditLog.Action values written by the referral module (the Referral row changes are written
    /// automatically by the audit interceptor: ReferralCreated, ReferralUpdated, ReferralStatusChanged).
    /// </summary>
    public static class ReferralAudit
    {
        // Every time the referred doctor opens the patient's records through a referral.
        public const string RecordsViewed = "ReferralRecordsViewed";

        public const string EntityName = "Referral";
    }
}
