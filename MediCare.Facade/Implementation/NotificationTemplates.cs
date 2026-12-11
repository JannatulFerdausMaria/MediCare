using System.Text.RegularExpressions;
using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Fills a template: every {{Name}} is replaced with its value (unknown or missing value = empty).
/// </summary>
public static class NotificationTemplateRenderer
{
    private static readonly Regex Token = new("\\{\\{\\s*([A-Za-z]+)\\s*\\}\\}", RegexOptions.Compiled);

    public static string Render(string? text, IReadOnlyDictionary<string, string?> values)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        return Token.Replace(text, m =>
            values.TryGetValue(m.Groups[1].Value, out var value) ? value ?? string.Empty : string.Empty);
    }

    // Placeholders in the text that the system does not know (probably a typo).
    public static List<string> UnknownPlaceholders(string? text)
    {
        if (string.IsNullOrEmpty(text)) return new List<string>();

        return Token.Matches(text)
            .Select(m => m.Groups[1].Value)
            .Where(name => !NotificationPlaceholder.All.Contains(name))
            .Distinct()
            .ToList();
    }

    // Values used for the preview and for a test message.
    public static Dictionary<string, string?> SampleValues(string hospitalName)
    {
        var day = DateTime.Today.AddDays(1);

        return new Dictionary<string, string?>
        {
            [NotificationPlaceholder.HospitalName] = hospitalName,
            [NotificationPlaceholder.PatientName] = "Rahim Uddin",
            [NotificationPlaceholder.PatientNo] = "P-000123",
            [NotificationPlaceholder.AppointmentNo] = "APT-20261208-0042",
            [NotificationPlaceholder.DoctorName] = "Dr. Nasrin Akter",
            [NotificationPlaceholder.Department] = "Cardiology",
            [NotificationPlaceholder.BranchName] = "Dhanmondi Branch",
            [NotificationPlaceholder.BranchPhone] = "01700-000000",
            [NotificationPlaceholder.Date] = day.ToString(NotificationRules.DateFormat),
            [NotificationPlaceholder.Time] = day.AddHours(10.5).ToString(NotificationRules.TimeFormat),
            [NotificationPlaceholder.Reason] = "Patient request",
            [NotificationPlaceholder.InvoiceNo] = "INV-20261207-0007",
            [NotificationPlaceholder.ReceiptNo] = "MR-000012",
            [NotificationPlaceholder.Amount] = "1,000.00 BDT",
            [NotificationPlaceholder.Method] = "Cash",
            [NotificationPlaceholder.FollowUpDate] = day.AddDays(6).ToString(NotificationRules.DateFormat),
            [NotificationPlaceholder.ReferralNo] = "REF-20261208-000015",
            [NotificationPlaceholder.FromDoctorName] = "Dr. Kamal Hossain",
            [NotificationPlaceholder.ClaimNo] = "CLM-20261208-000004",
            [NotificationPlaceholder.ClaimStatus] = "approved",
            [NotificationPlaceholder.InsuranceProvider] = "Green Delta Insurance"
        };
    }
}

/// <summary>
/// The starting templates (FR-53). They are added to NotificationTemplate when the app starts, only if the
/// code is missing, so an admin's changes are never overwritten. The admin edits them on the Templates screen.
/// </summary>
public static class NotificationDefaultTemplates
{
    public record DefaultTemplate(string Type, string Channel, string? Subject, string Body);

    private const string Sign = "\n\nThank you,\n{{HospitalName}}";

    public static readonly DefaultTemplate[] All =
    {
        // ---- Appointment confirmed (booking) ----
        new(NotificationType.AppointmentConfirmed, NotificationChannel.Sms, null,
            "{{HospitalName}}: Appointment {{AppointmentNo}} confirmed with {{DoctorName}} on {{Date}} at {{Time}}, {{BranchName}}. Please come 15 min early."),
        new(NotificationType.AppointmentConfirmed, NotificationChannel.Email, "Appointment confirmed: {{AppointmentNo}}",
            "Dear {{PatientName}},\n\nYour appointment is confirmed.\n\nAppointment no: {{AppointmentNo}}\nDoctor: {{DoctorName}} ({{Department}})\nBranch: {{BranchName}}\nDate: {{Date}}\nTime: {{Time}}\n\nPlease come 15 minutes early with this appointment number. To change or cancel, log in to MediCare or call {{BranchPhone}}." + Sign),

        // ---- Rescheduled ----
        new(NotificationType.AppointmentRescheduled, NotificationChannel.Sms, null,
            "{{HospitalName}}: Appointment {{AppointmentNo}} moved to {{Date}} at {{Time}} with {{DoctorName}}, {{BranchName}}."),
        new(NotificationType.AppointmentRescheduled, NotificationChannel.Email, "Appointment rescheduled: {{AppointmentNo}}",
            "Dear {{PatientName}},\n\nYour appointment {{AppointmentNo}} has a new time.\n\nDoctor: {{DoctorName}} ({{Department}})\nBranch: {{BranchName}}\nNew date: {{Date}}\nNew time: {{Time}}" + Sign),

        // ---- Cancelled ----
        new(NotificationType.AppointmentCancelled, NotificationChannel.Sms, null,
            "{{HospitalName}}: Appointment {{AppointmentNo}} with {{DoctorName}} on {{Date}} {{Time}} is cancelled. Reason: {{Reason}}"),
        new(NotificationType.AppointmentCancelled, NotificationChannel.Email, "Appointment cancelled: {{AppointmentNo}}",
            "Dear {{PatientName}},\n\nYour appointment {{AppointmentNo}} with {{DoctorName}} on {{Date}} at {{Time}} ({{BranchName}}) has been cancelled.\nReason: {{Reason}}\n\nYou can book a new time on the MediCare website or call {{BranchPhone}}." + Sign),

        // ---- Reminder ----
        new(NotificationType.AppointmentReminder, NotificationChannel.Sms, null,
            "{{HospitalName}} reminder: Appt {{AppointmentNo}} with {{DoctorName}} on {{Date}} at {{Time}}, {{BranchName}}."),
        new(NotificationType.AppointmentReminder, NotificationChannel.Email, "Reminder: appointment on {{Date}} at {{Time}}",
            "Dear {{PatientName}},\n\nThis is a reminder of your appointment.\n\nAppointment no: {{AppointmentNo}}\nDoctor: {{DoctorName}} ({{Department}})\nBranch: {{BranchName}}\nDate: {{Date}}\nTime: {{Time}}\n\nIf you cannot come, please cancel or reschedule so another patient can use the time." + Sign),

        // ---- Payment ----
        new(NotificationType.PaymentReceived, NotificationChannel.Sms, null,
            "{{HospitalName}}: Payment {{Amount}} received for invoice {{InvoiceNo}} ({{Method}}). Receipt {{ReceiptNo}}. Thank you."),
        new(NotificationType.PaymentReceived, NotificationChannel.Email, "Payment received: {{ReceiptNo}}",
            "Dear {{PatientName}},\n\nWe received your payment.\n\nAmount: {{Amount}}\nMethod: {{Method}}\nInvoice: {{InvoiceNo}}\nMoney receipt: {{ReceiptNo}}\nDate: {{Date}}\n\nYou can see and print the receipt under My Invoices on MediCare." + Sign),

        // ---- Refund ----
        new(NotificationType.RefundCompleted, NotificationChannel.Sms, null,
            "{{HospitalName}}: Refund {{Amount}} for invoice {{InvoiceNo}} is completed ({{Method}})."),
        new(NotificationType.RefundCompleted, NotificationChannel.Email, "Refund completed: {{InvoiceNo}}",
            "Dear {{PatientName}},\n\nYour refund is completed.\n\nAmount: {{Amount}}\nOriginal payment: {{ReceiptNo}} ({{Method}})\nInvoice: {{InvoiceNo}}\nReason: {{Reason}}" + Sign),

        // ---- Waitlist offer (used when the Waitlist module is built) ----
        new(NotificationType.WaitlistOffer, NotificationChannel.Sms, null,
            "{{HospitalName}}: A slot with {{DoctorName}} is free on {{Date}} at {{Time}}, {{BranchName}}. Log in within 15 min to take it."),
        new(NotificationType.WaitlistOffer, NotificationChannel.Email, "A slot is free with {{DoctorName}}",
            "Dear {{PatientName}},\n\nGood news: a slot is now free.\n\nDoctor: {{DoctorName}} ({{Department}})\nBranch: {{BranchName}}\nDate: {{Date}}\nTime: {{Time}}\n\nThe slot is held for you for 15 minutes. Log in to MediCare to confirm it." + Sign),

        // ---- Follow-up reminder (FR-55) ----
        new(NotificationType.FollowUpReminder, NotificationChannel.Sms, null,
            "{{HospitalName}}: Your follow-up with {{DoctorName}} is on {{FollowUpDate}}. Please book a time online or call {{BranchPhone}}."),
        new(NotificationType.FollowUpReminder, NotificationChannel.Email, "Follow-up visit on {{FollowUpDate}}",
            "Dear {{PatientName}},\n\n{{DoctorName}} ({{Department}}) asked you to come back for a follow-up on {{FollowUpDate}}.\n\nPlease book a time on the MediCare website, or call {{BranchName}} at {{BranchPhone}}." + Sign),

        // ---- Referral (Task 17). Reason / clinical notes are never put in a message (private). ----
        new(NotificationType.ReferralCreated, NotificationChannel.Sms, null,
            "{{HospitalName}}: {{FromDoctorName}} referred you to {{DoctorName}}, {{Department}}, {{BranchName}}. Ref {{ReferralNo}}, valid until {{Date}}. Book a visit on MediCare or call {{BranchPhone}}."),
        new(NotificationType.ReferralCreated, NotificationChannel.Email, "You have a referral: {{ReferralNo}}",
            "Dear {{PatientName}},\n\n{{FromDoctorName}} has referred you to another doctor.\n\nReferral no: {{ReferralNo}}\nReferred to: {{DoctorName}} ({{Department}})\nBranch: {{BranchName}}\nValid until: {{Date}}\n\nLog in to MediCare and open My Referrals to book a visit, or call {{BranchPhone}}." + Sign),
        new(NotificationType.ReferralAccepted, NotificationChannel.Sms, null,
            "{{HospitalName}}: {{DoctorName}} ({{Department}}, {{BranchName}}) accepted your referral {{ReferralNo}}. Please book a visit before {{Date}}."),
        new(NotificationType.ReferralAccepted, NotificationChannel.Email, "Referral accepted: {{ReferralNo}}",
            "Dear {{PatientName}},\n\n{{DoctorName}} ({{Department}}, {{BranchName}}) has accepted your referral {{ReferralNo}}.\n\nPlease book a visit before {{Date}}: log in to MediCare and open My Referrals, or call {{BranchPhone}}." + Sign),

        // ---- Insurance & Claims (Task 18): insurer approved / partly approved / rejected / paid a claim. ----
        new(NotificationType.InsuranceClaimUpdated, NotificationChannel.Sms, null,
            "{{HospitalName}}: Your insurance claim {{ClaimNo}} ({{InsuranceProvider}}) for invoice {{InvoiceNo}} is {{ClaimStatus}}: {{Amount}}. See My Invoices on MediCare or call {{BranchPhone}}."),
        new(NotificationType.InsuranceClaimUpdated, NotificationChannel.Email, "Insurance claim {{ClaimNo}}: {{ClaimStatus}}",
            "Dear {{PatientName}},\n\nYour insurance claim has an update.\n\nClaim no: {{ClaimNo}}\nInsurance: {{InsuranceProvider}}\nInvoice: {{InvoiceNo}}\nStatus: {{ClaimStatus}}\nAmount: {{Amount}}\nDate: {{Date}}\n\nLog in to MediCare and open My Insurance or My Invoices to see what is still due, or call {{BranchName}} at {{BranchPhone}}." + Sign),
    };

    public static DefaultTemplate? Find(string templateCode) =>
        All.FirstOrDefault(t => NotificationType.TemplateCode(t.Type, t.Channel) == templateCode);

    public static NotificationTemplate ToEntity(DefaultTemplate t, DateTime now) => new()
    {
        TemplateCode = NotificationType.TemplateCode(t.Type, t.Channel),
        Channel = t.Channel,
        Subject = t.Subject,
        Body = t.Body,
        IsActive = true,
        UpdatedAt = now
    };
}
