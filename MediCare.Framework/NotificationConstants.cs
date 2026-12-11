namespace MediCare.Framework
{
    /// <summary>
    /// Notification.Channel and NotificationTemplate.Channel (max 20 characters).
    /// </summary>
    public static class NotificationChannel
    {
        public const string Sms = "SMS";
        public const string Email = "Email";

        public static readonly string[] All = { Sms, Email };

        public static string Icon(string channel) => channel == Sms ? "bi-phone" : "bi-envelope";
    }

    /// <summary>
    /// Notification.Status (max 20 characters).
    ///  Queued    - waiting to be sent (ScheduledAt = not before this time).
    ///  Sending   - the background job took it and is sending it right now.
    ///  Retrying  - the last attempt failed; it is tried again at ScheduledAt.
    ///  Sent      - the provider accepted it.
    ///  Failed    - every attempt failed (MaxAttempts reached). Visible to the admin, can be retried by hand.
    ///  Cancelled - stopped by the admin before it was sent.
    /// </summary>
    public static class NotificationStatus
    {
        public const string Queued = "Queued";
        public const string Sending = "Sending";
        public const string Retrying = "Retrying";
        public const string Sent = "Sent";
        public const string Failed = "Failed";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Queued, Sending, Retrying, Sent, Failed, Cancelled };

        // Still waiting for the background job.
        public static readonly string[] Waiting = { Queued, Retrying };

        public static string Badge(string status) => status switch
        {
            Sent => "bg-success",
            Failed => "bg-danger",
            Retrying => "bg-warning text-dark",
            Sending => "bg-info text-dark",
            Cancelled => "bg-secondary",
            _ => "bg-primary"
        };
    }

    /// <summary>
    /// NotificationDelivery.Status: the result of one attempt (max 20 characters).
    /// </summary>
    public static class DeliveryStatus
    {
        public const string Sent = "Sent";
        public const string Failed = "Failed";
    }

    /// <summary>
    /// Notification.NotificationType (max 50 characters): what the message is about (FR-53).
    /// Each type has one template per channel, code "{Type}.{Channel}", for example "AppointmentConfirmed.SMS".
    /// </summary>
    public static class NotificationType
    {
        public const string AppointmentConfirmed = "AppointmentConfirmed";
        public const string AppointmentRescheduled = "AppointmentRescheduled";
        public const string AppointmentCancelled = "AppointmentCancelled";
        public const string AppointmentReminder = "AppointmentReminder";
        public const string PaymentReceived = "PaymentReceived";
        public const string RefundCompleted = "RefundCompleted";
        public const string WaitlistOffer = "WaitlistOffer";
        public const string FollowUpReminder = "FollowUpReminder";
        public const string ReferralCreated = "ReferralCreated";     // Task 17
        public const string ReferralAccepted = "ReferralAccepted";   // Task 17
        public const string InsuranceClaimUpdated = "InsuranceClaimUpdated";   // Task 18
        public const string Test = "Test";

        // Types that have templates (Test uses any template, or a plain text).
        public static readonly string[] WithTemplates =
        {
            AppointmentConfirmed, AppointmentRescheduled, AppointmentCancelled, AppointmentReminder,
            PaymentReceived, RefundCompleted, WaitlistOffer, FollowUpReminder,
            ReferralCreated, ReferralAccepted,
            InsuranceClaimUpdated
        };

        public static readonly string[] All = WithTemplates.Append(Test).ToArray();

        public static string TemplateCode(string type, string channel) => $"{type}.{channel}";

        public static string Label(string type) => type switch
        {
            AppointmentConfirmed => "Appointment confirmed",
            AppointmentRescheduled => "Appointment rescheduled",
            AppointmentCancelled => "Appointment cancelled",
            AppointmentReminder => "Appointment reminder",
            PaymentReceived => "Payment received",
            RefundCompleted => "Refund completed",
            WaitlistOffer => "Waitlist slot offer",
            FollowUpReminder => "Follow-up reminder",
            ReferralCreated => "Referral made",
            ReferralAccepted => "Referral accepted",
            InsuranceClaimUpdated => "Insurance claim update",
            Test => "Test message",
            _ => type
        };
    }

    /// <summary>
    /// Placeholders that can be used in a template, like {{PatientName}}.
    /// A value that is not known for a message is left empty.
    /// </summary>
    public static class NotificationPlaceholder
    {
        public const string HospitalName = "HospitalName";
        public const string PatientName = "PatientName";
        public const string PatientNo = "PatientNo";
        public const string AppointmentNo = "AppointmentNo";
        public const string DoctorName = "DoctorName";
        public const string Department = "Department";
        public const string BranchName = "BranchName";
        public const string BranchPhone = "BranchPhone";
        public const string Date = "Date";
        public const string Time = "Time";
        public const string Reason = "Reason";
        public const string InvoiceNo = "InvoiceNo";
        public const string ReceiptNo = "ReceiptNo";
        public const string Amount = "Amount";
        public const string Method = "Method";
        public const string FollowUpDate = "FollowUpDate";
        public const string ReferralNo = "ReferralNo";           // Task 17
        public const string FromDoctorName = "FromDoctorName";   // Task 17: the doctor who referred
        public const string ClaimNo = "ClaimNo";                 // Task 18
        public const string ClaimStatus = "ClaimStatus";         // Task 18: "approved", "rejected" ...
        public const string InsuranceProvider = "InsuranceProvider";   // Task 18

        public static readonly string[] All =
        {
            HospitalName, PatientName, PatientNo, AppointmentNo, DoctorName, Department, BranchName, BranchPhone,
            Date, Time, Reason, InvoiceNo, ReceiptNo, Amount, Method, FollowUpDate, ReferralNo, FromDoctorName,
            ClaimNo, ClaimStatus, InsuranceProvider
        };

        public static string Token(string name) => "{{" + name + "}}";
    }

    /// <summary>
    /// Fixed limits for notifications. The changeable values are in NotificationSettings.
    /// </summary>
    public static class NotificationRules
    {
        public const int MaxSubjectLength = 250;
        public const int MaxBodyLength = 4000;
        public const int MaxSmsLength = 480;          // 3 SMS parts; longer SMS bodies are refused on save
        public const int MaxRecipientLength = 250;
        public const int MaxProviderResponseLength = 2000;

        // A notification stuck in "Sending" longer than this (app stopped while sending) is tried again.
        public const int StuckSendingMinutes = 5;

        // How far back the job looks for notifications already queued for an event (no duplicates).
        public const int DuplicateCheckDays = 7;

        public const string DateFormat = "dd MMM yyyy";
        public const string TimeFormat = "hh:mm tt";
    }

    /// <summary>
    /// Changeable notification settings (FR-54). Read from the "Notifications" section of
    /// appsettings.json / User Secrets. Every value has a safe default, so the section is optional.
    /// </summary>
    public class NotificationSettings
    {
        public const string SectionName = "Notifications";

        // false = nothing is queued or sent (the screens still work).
        public bool Enabled { get; set; } = true;

        // Total tries for one message (first try + retries). BR-24 default 3.
        public int MaxAttempts { get; set; } = 3;

        // Wait before retry 1. Each next retry waits twice as long (1 min, 2 min, 4 min ...).
        public int RetryBaseDelaySeconds { get; set; } = 60;

        // How often the background job runs.
        public int JobIntervalSeconds { get; set; } = 30;

        // Most messages sent in one job run.
        public int BatchSize { get; set; } = 50;

        // Booking / payment events newer than this are turned into messages.
        public int EventLookbackMinutes { get; set; } = 120;

        // Appointment reminder: this many hours before the appointment.
        public int ReminderHoursBefore { get; set; } = 24;

        // Follow-up reminder (BR-25): this many days before the follow-up date, and on the day, at SendHour.
        public int FollowUpDaysBefore { get; set; } = 2;
        public int FollowUpSendHour { get; set; } = 9;

        public string HospitalName { get; set; } = "MediCare";

        // "Sandbox" = no real SMS / email. Messages are written to files in Sandbox.OutboxFolder.
        public string SmsProvider { get; set; } = "Sandbox";
        public string EmailProvider { get; set; } = "Sandbox";

        public SandboxNotificationSettings Sandbox { get; set; } = new();

        // Wait before attempt (attemptNo + 1), after attempt attemptNo failed.
        public TimeSpan RetryDelay(int failedAttemptNo)
        {
            var seconds = Math.Max(1, RetryBaseDelaySeconds) * Math.Pow(2, Math.Clamp(failedAttemptNo - 1, 0, 10));
            return TimeSpan.FromSeconds(Math.Min(seconds, TimeSpan.FromHours(6).TotalSeconds));
        }

        // Keeps every number in a sensible range (a typo in the config must not break the job).
        public NotificationSettings Normalize()
        {
            MaxAttempts = Math.Clamp(MaxAttempts, 1, 10);
            RetryBaseDelaySeconds = Math.Clamp(RetryBaseDelaySeconds, 5, 3600);
            JobIntervalSeconds = Math.Clamp(JobIntervalSeconds, 5, 600);
            BatchSize = Math.Clamp(BatchSize, 1, 500);
            EventLookbackMinutes = Math.Clamp(EventLookbackMinutes, 10, 24 * 60);
            ReminderHoursBefore = Math.Clamp(ReminderHoursBefore, 1, 72);
            FollowUpDaysBefore = Math.Clamp(FollowUpDaysBefore, 1, 14);
            FollowUpSendHour = Math.Clamp(FollowUpSendHour, 0, 23);
            HospitalName = string.IsNullOrWhiteSpace(HospitalName) ? "MediCare" : HospitalName.Trim();
            return this;
        }
    }

    public class SandboxNotificationSettings
    {
        // Folder for the fake SMS / email "outbox" (relative = inside the MediCare.Web.UI folder).
        public string OutboxFolder { get; set; } = "App_Data/notification-outbox";

        // Test helper: SMS to a number ending with this, or email starting with "fail", is refused by the
        // sandbox provider, so the retry and the Failed status can be seen (TC-23).
        public string FailPhoneSuffix { get; set; } = "0000";
        public string FailEmailPrefix { get; set; } = "fail";
    }
}
