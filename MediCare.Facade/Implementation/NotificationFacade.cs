using System.Globalization;
using System.Text.Json;
using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// SMS &amp; Email Notification engine (FR-53 to FR-55, BR-24, BR-25).
///
/// 1. QUEUE: the background job looks at what happened (appointment confirmed / rescheduled / cancelled,
///    appointment tomorrow, payment received, refund completed, follow-up date coming) and adds one
///    Notification row per channel (SMS + Email) from the active template. Payload keeps a reference
///    ("ref") of the event, so the same event never gets two messages, even if the job runs again.
/// 2. SEND: due rows are "claimed" one by one with a single UPDATE (Queued/Retrying -> Sending), so a row is
///    never sent by two workers. Every attempt is saved in NotificationDelivery (attempt no, provider answer).
/// 3. RETRY: a failed attempt is tried again after 1, 2, 4 ... minutes, up to MaxAttempts (default 3).
///    After that the status is Failed and the admin sees it in the log (and can retry by hand).
///
/// Notifications never stop the main work: booking / payment are already saved before a message is made.
/// </summary>
public class NotificationFacade : INotificationFacade
{
    private readonly INotificationRepository _repository;
    private readonly INotificationTemplateRepository _templates;
    private readonly INotificationEventRepository _events;
    private readonly ISmsSender _sms;
    private readonly IEmailSender _email;
    private readonly NotificationSettings _settings;
    private readonly ISystemSettingFacade _systemSettings;

    public NotificationFacade(
        INotificationRepository repository,
        INotificationTemplateRepository templates,
        INotificationEventRepository events,
        ISmsSender sms,
        IEmailSender email,
        NotificationSettings settings,
        ISystemSettingFacade systemSettings)
    {
        _repository = repository;
        _templates = templates;
        _events = events;
        _sms = sms;
        _email = email;
        _settings = settings;
        _systemSettings = systemSettings;
    }

    // Task 15: on only when appsettings.json (Notifications:Enabled) AND the "SMS & Email notifications" setting are on.
    public async Task<bool> IsEnabledAsync()
        => _settings.Enabled && await _systemSettings.GetBoolAsync(SettingKeys.NotificationEnabled);

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<Notification?> GetByIdAsync(long notificationId) => _repository.GetByIdAsync(notificationId);
    public Task<IEnumerable<Notification>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(Notification entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(Notification entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long notificationId) => _repository.DeleteAsync(notificationId);

    public string ReadBody(Notification notification) => NotificationPayload.ReadBody(notification.Payload);

    // ---------------- Job ----------------

    public async Task<NotificationJobResult> RunJobAsync(CancellationToken cancellationToken)
    {
        var result = new NotificationJobResult();

        if (!await IsEnabledAsync())
        {
            result.Disabled = true;
            return result;
        }

        var now = DateTime.Now;

        // App stopped while sending: try those again.
        result.Recovered = await _repository.RecoverStuckAsync(now.AddMinutes(-NotificationRules.StuckSendingMinutes), now);

        result.Queued = await QueueNewEventsAsync(now);

        var due = await _repository.GetDueIdsAsync(DateTime.Now, _settings.BatchSize);

        foreach (var id in due)
        {
            if (cancellationToken.IsCancellationRequested) break;

            var status = await SendOneAsync(id, cancellationToken);

            switch (status)
            {
                case NotificationStatus.Sent: result.Sent++; break;
                case NotificationStatus.Retrying: result.Retrying++; break;
                case NotificationStatus.Failed: result.Failed++; break;
            }
        }

        return result;
    }

    // ---------------- 1. Queue messages for new events ----------------

    private async Task<int> QueueNewEventsAsync(DateTime now)
    {
        var context = new QueueContext(
            await LoadTemplatesAsync(),
            await LoadSentRefsAsync(now));

        var since = now.AddMinutes(-_settings.EventLookbackMinutes);

        // a) Appointment confirmed / rescheduled / cancelled.
        foreach (var change in await _events.GetStatusChangesAsync(since))
        {
            var appointment = change.Appointment;
            string? type = null;

            if (change.NewStatus == AppointmentStatus.Confirmed && change.OldStatus != AppointmentStatus.Confirmed)
            {
                // Confirmed and then cancelled / expired before the job ran: only the cancel message matters.
                if (appointment.Status == AppointmentStatus.Confirmed || appointment.Status == AppointmentStatus.Completed)
                {
                    type = NotificationType.AppointmentConfirmed;
                }
            }
            else if (change.NewStatus == AppointmentStatus.Confirmed && change.OldStatus == AppointmentStatus.Confirmed &&
                     (change.Reason ?? "").StartsWith("Rescheduled", StringComparison.OrdinalIgnoreCase))
            {
                if (appointment.Status == AppointmentStatus.Confirmed)
                {
                    type = NotificationType.AppointmentRescheduled;
                }
            }
            else if (change.NewStatus == AppointmentStatus.Cancelled && change.OldStatus == AppointmentStatus.Confirmed)
            {
                // A Pending hold that is cancelled never got a confirmation, so no message is needed.
                type = NotificationType.AppointmentCancelled;
            }
            else if (change.NewStatus == AppointmentStatus.Pending && change.OldStatus is null &&
                     appointment.Status == AppointmentStatus.Pending &&
                     (change.Reason ?? "").StartsWith(WaitlistRules.OfferReason, StringComparison.OrdinalIgnoreCase))
            {
                // Task 26 (BR-04): a free slot is held for a waitlisted patient. Already answered = no message.
                type = NotificationType.WaitlistOffer;
            }

            if (type is null) continue;

            var values = AppointmentValues(appointment);
            values[NotificationPlaceholder.Reason] = type == NotificationType.AppointmentCancelled
                ? appointment.CancellationReason ?? change.Reason
                : change.Reason;

            Queue(context, type, appointment.Patient, values, $"APPT-H{change.AppointmentStatusHistoryId}", null, now);
        }

        // b) Appointment reminder, ReminderHoursBefore hours before the visit.
        // Task 15: hours come from the "Appointment reminder time" setting.
        var reminderWindow = TimeSpan.FromHours(await _systemSettings.GetIntAsync(SettingKeys.NotificationReminderHoursBefore));

        foreach (var appointment in await _events.GetConfirmedStartingAsync(now, now.Add(reminderWindow)))
        {
            var start = appointment.ScheduleSlot.SlotDate.Date.Add(appointment.ScheduleSlot.StartTime);

            // Booked inside the reminder window: the confirmation message was just sent, no reminder needed.
            if (appointment.CreatedAt > start - reminderWindow) continue;

            Queue(context, NotificationType.AppointmentReminder, appointment.Patient, AppointmentValues(appointment),
                  $"APPT{appointment.AppointmentId}-REM-S{appointment.ScheduleSlotId}", null, now);
        }

        // c) Payment received (desk payment or online payment confirmed by the gateway webhook).
        foreach (var payment in await _events.GetSuccessfulPaymentsAsync(since))
        {
            var invoice = payment.Invoice;
            var values = BaseValues(invoice.Patient);
            values[NotificationPlaceholder.InvoiceNo] = invoice.InvoiceNo;
            values[NotificationPlaceholder.ReceiptNo] = PaymentRules.ReceiptNo(payment.PaymentId);
            values[NotificationPlaceholder.Amount] = Money(payment.Amount, payment.Currency);
            values[NotificationPlaceholder.Method] = PaymentMethod.Label(payment.PaymentMethod);
            values[NotificationPlaceholder.Date] = (payment.PaidAt ?? payment.VerifiedAt ?? now).ToString(NotificationRules.DateFormat, Culture);
            values[NotificationPlaceholder.BranchName] = invoice.Branch?.BranchName;
            values[NotificationPlaceholder.BranchPhone] = invoice.Branch?.Phone;

            Queue(context, NotificationType.PaymentReceived, invoice.Patient, values, $"PAY{payment.PaymentId}", null, now);
        }

        // d) Refund completed.
        foreach (var refund in await _events.GetCompletedRefundsAsync(since))
        {
            var payment = refund.Payment;
            var invoice = payment.Invoice;
            var values = BaseValues(invoice.Patient);
            values[NotificationPlaceholder.InvoiceNo] = invoice.InvoiceNo;
            values[NotificationPlaceholder.ReceiptNo] = PaymentRules.ReceiptNo(payment.PaymentId);
            values[NotificationPlaceholder.Amount] = Money(refund.RefundAmount, payment.Currency);
            values[NotificationPlaceholder.Method] = PaymentMethod.Label(payment.PaymentMethod);
            values[NotificationPlaceholder.Reason] = refund.Reason;
            values[NotificationPlaceholder.Date] = (refund.ApprovedAt ?? now).ToString(NotificationRules.DateFormat, Culture);
            values[NotificationPlaceholder.BranchName] = invoice.Branch?.BranchName;
            values[NotificationPlaceholder.BranchPhone] = invoice.Branch?.Phone;

            Queue(context, NotificationType.RefundCompleted, invoice.Patient, values, $"RF{refund.RefundId}", null, now);
        }

        // e) Follow-up reminders (FR-55, BR-25): FollowUpDaysBefore days before, and on the day, at FollowUpSendHour.
        //    Not sent if the patient already booked again with the same doctor. If the doctor changes the date,
        //    the reference (which has the date in it) changes too, so the new date gets its own reminders.
        var today = now.Date;

        foreach (var consultation in await _events.GetFollowUpsAsync(today, today.AddDays(_settings.FollowUpDaysBefore)))
        {
            var followUp = consultation.FollowUpDate!.Value.Date;
            var beforeAt = followUp.AddDays(-_settings.FollowUpDaysBefore).AddHours(_settings.FollowUpSendHour);
            var onDayAt = followUp.AddHours(_settings.FollowUpSendHour);

            string? which = null;

            if (followUp > today && now >= beforeAt) which = "B";          // before the day
            else if (followUp == today && now >= onDayAt) which = "D";     // on the day

            if (which is null) continue;

            var reference = $"FU{consultation.ConsultationId}-{followUp:yyyyMMdd}-{which}";

            if (context.AllChannelsDone(reference)) continue;

            if (await _events.HasFollowUpBookingAsync(consultation.PatientId, consultation.DoctorId,
                                                      consultation.AppointmentId, consultation.StartedAt))
            {
                continue;
            }

            var dbd = consultation.Appointment?.ScheduleSlot?.DoctorBranchDepartment;
            var values = BaseValues(consultation.Patient);
            values[NotificationPlaceholder.DoctorName] = consultation.Doctor?.FullName;
            values[NotificationPlaceholder.Department] = dbd?.BranchDepartment?.Department?.DepartmentName;
            values[NotificationPlaceholder.BranchName] = dbd?.BranchDepartment?.Branch?.BranchName;
            values[NotificationPlaceholder.BranchPhone] = dbd?.BranchDepartment?.Branch?.Phone;
            values[NotificationPlaceholder.FollowUpDate] = followUp.ToString(NotificationRules.DateFormat, Culture);
            values[NotificationPlaceholder.Date] = followUp.ToString(NotificationRules.DateFormat, Culture);

            Queue(context, NotificationType.FollowUpReminder, consultation.Patient, values, reference, null, now);
        }

        if (context.Added > 0)
        {
            await _repository.SaveAsync();
        }

        return context.Added;
    }

    public async Task<int> QueueForPatientAsync(string notificationType, int patientId, IDictionary<string, string?> values,
                                                string referenceKey, DateTime? scheduledAt = null)
    {
        if (!await IsEnabledAsync()) return 0;

        var patient = await _events.GetPatientAsync(patientId);

        if (patient is null || string.IsNullOrWhiteSpace(referenceKey)) return 0;

        var now = DateTime.Now;
        var context = new QueueContext(await LoadTemplatesAsync(), await LoadSentRefsAsync(now));
        var all = BaseValues(patient);

        foreach (var pair in values)
        {
            all[pair.Key] = pair.Value;
        }

        Queue(context, notificationType, patient, all, referenceKey.Trim(), scheduledAt, now);

        if (context.Added > 0)
        {
            await _repository.SaveAsync();
        }

        return context.Added;
    }

    // Adds the SMS and the email row for one event (if the template is active, the patient has that contact,
    // and this event was not queued before).
    private void Queue(QueueContext context, string type, Patient? patient, Dictionary<string, string?> values,
                       string reference, DateTime? scheduledAt, DateTime now)
    {
        if (patient is null) return;

        foreach (var channel in NotificationChannel.All)
        {
            if (context.Done(reference, channel)) continue;

            if (!context.Templates.TryGetValue(NotificationType.TemplateCode(type, channel), out var template) || !template.IsActive)
            {
                continue;
            }

            var recipient = channel == NotificationChannel.Sms ? CleanPhone(patient.Phone) : CleanEmail(patient.Email ?? patient.User?.Email);

            if (recipient is null) continue;

            var subject = channel == NotificationChannel.Email
                ? Cut(NotificationTemplateRenderer.Render(template.Subject, values), NotificationRules.MaxSubjectLength)
                : null;

            _repository.Add(new Notification
            {
                NotificationTemplateId = template.NotificationTemplateId,
                UserId = patient.UserId,
                PatientId = patient.PatientId,
                NotificationType = type,
                Channel = channel,
                Recipient = recipient,
                Subject = subject,
                Payload = NotificationPayload.Create(reference, NotificationTemplateRenderer.Render(template.Body, values)),
                Status = NotificationStatus.Queued,
                ScheduledAt = scheduledAt,
                CreatedAt = now
            });

            context.MarkDone(reference, channel);
            context.Added++;
        }
    }

    private async Task<Dictionary<string, NotificationTemplate>> LoadTemplatesAsync()
    {
        return (await _templates.GetAllOrderedAsync())
            .GroupBy(t => t.TemplateCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
    }

    // "ref|channel" of every notification made in the last few days.
    private async Task<HashSet<string>> LoadSentRefsAsync(DateTime now)
    {
        var rows = await _repository.GetRecentPayloadStartsAsync(now.AddDays(-NotificationRules.DuplicateCheckDays),
                                                                  NotificationPayload.RefReadLength);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (channel, start) in rows)
        {
            var reference = NotificationPayload.ReadRef(start);
            if (reference is not null) set.Add(QueueContext.Key(reference, channel));
        }

        return set;
    }

    // ---------------- 2 + 3. Send and retry ----------------

    // Sends one notification if it is still waiting. Returns its new status (or null if someone else took it).
    private async Task<string?> SendOneAsync(long notificationId, CancellationToken cancellationToken)
    {
        if (!await _repository.TryClaimAsync(notificationId, DateTime.Now))
        {
            return null;
        }

        var (notification, lastAttempt) = await _repository.GetForSendAsync(notificationId);

        if (notification is null)
        {
            return null;
        }

        var attemptNo = (short)(lastAttempt + 1);
        var body = NotificationPayload.ReadBody(notification.Payload);
        string provider;
        NotificationSendResult answer;

        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(30));

            try
            {
                if (notification.Channel == NotificationChannel.Sms)
                {
                    provider = _sms.ProviderName;
                    answer = await _sms.SendAsync(notification.Recipient, body, timeout.Token);
                }
                else
                {
                    provider = _email.ProviderName;
                    answer = await _email.SendAsync(notification.Recipient, notification.Subject ?? "", body, timeout.Token);
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                provider = notification.Channel == NotificationChannel.Sms ? _sms.ProviderName : _email.ProviderName;
                answer = NotificationSendResult.Fail("Timeout: the provider did not answer in 30 seconds.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                provider = notification.Channel == NotificationChannel.Sms ? _sms.ProviderName : _email.ProviderName;
                answer = NotificationSendResult.Fail($"{ex.GetType().Name}: {ex.Message}");
            }
        }

        var now = DateTime.Now;

        // BR-24: every attempt is logged with the provider's answer and the time.
        _repository.Add(new NotificationDelivery
        {
            NotificationId = notificationId,
            AttemptNo = attemptNo,
            ProviderName = Cut(provider, 100),
            ProviderResponse = Cut(answer.Response, NotificationRules.MaxProviderResponseLength),
            Status = answer.Success ? DeliveryStatus.Sent : DeliveryStatus.Failed,
            AttemptedAt = now
        });
        await _repository.SaveAsync();

        string status;
        DateTime? nextTry = null;

        if (answer.Success)
        {
            status = NotificationStatus.Sent;
        }
        else if (attemptNo < _settings.MaxAttempts)
        {
            status = NotificationStatus.Retrying;
            nextTry = now.Add(_settings.RetryDelay(attemptNo));
        }
        else
        {
            status = NotificationStatus.Failed;
        }

        await _repository.SetResultAsync(notificationId, status, answer.Success ? now : null, nextTry);
        return status;
    }

    // ---------------- Screens ----------------

    public Task<List<Notification>> SearchAsync(DateTime? date, string? status, string? channel, string? type, string? text)
        => _repository.SearchAsync(date, status, channel, type, string.IsNullOrWhiteSpace(text) ? null : text.Trim(), 300);

    public Task<Dictionary<string, int>> CountByStatusAsync(DateTime? since) => _repository.CountByStatusAsync(since);

    public Task<Notification?> GetDetailsAsync(long notificationId) => _repository.GetDetailsAsync(notificationId);

    // ---------------- Admin actions ----------------

    public async Task<NotificationActionResult> RetryNowAsync(long notificationId, string userId, string? ipAddress,
                                                              CancellationToken cancellationToken)
    {
        if (!await _repository.RequeueAsync(notificationId, DateTime.Now))
        {
            return NotificationActionResult.Fail("Only a Queued, Retrying or Failed message can be sent again.", notificationId);
        }

        Audit("NotificationRetried", notificationId, userId, ipAddress, new { By = "Admin" });
        await _repository.SaveAsync();

        var status = await SendOneAsync(notificationId, cancellationToken);
        return Describe(status, notificationId);
    }

    public async Task<NotificationActionResult> CancelAsync(long notificationId, string userId, string? ipAddress)
    {
        if (!await _repository.CancelAsync(notificationId))
        {
            return NotificationActionResult.Fail("Only a Queued or Retrying message can be cancelled.", notificationId);
        }

        Audit("NotificationCancelled", notificationId, userId, ipAddress, new { Status = NotificationStatus.Cancelled });
        await _repository.SaveAsync();

        return NotificationActionResult.Ok("Message cancelled. It will not be sent.", notificationId);
    }

    public async Task<NotificationActionResult> SendTestAsync(string channel, string recipient, string? templateCode,
                                                              string userId, string? ipAddress, CancellationToken cancellationToken)
    {
        if (!NotificationChannel.All.Contains(channel))
        {
            return NotificationActionResult.Fail("Choose SMS or Email.");
        }

        var to = channel == NotificationChannel.Sms ? CleanPhone(recipient) : CleanEmail(recipient);

        if (to is null)
        {
            return NotificationActionResult.Fail(channel == NotificationChannel.Sms
                ? "Write a valid mobile number (for example 01712345678)."
                : "Write a valid email address.");
        }

        NotificationTemplate? template = null;

        if (!string.IsNullOrWhiteSpace(templateCode))
        {
            template = await _templates.GetByCodeAsync(templateCode);

            if (template is null || template.Channel != channel)
            {
                return NotificationActionResult.Fail($"Choose a {channel} template.");
            }
        }

        var values = NotificationTemplateRenderer.SampleValues(_settings.HospitalName);
        var body = template is not null
            ? NotificationTemplateRenderer.Render(template.Body, values)
            : $"{_settings.HospitalName}: test message sent at {DateTime.Now:dd MMM yyyy hh:mm tt}. If you got this, {channel} works.";
        var subject = channel == NotificationChannel.Email
            ? Cut(template is not null ? NotificationTemplateRenderer.Render(template.Subject, values) : $"{_settings.HospitalName} test email", NotificationRules.MaxSubjectLength)
            : null;

        var now = DateTime.Now;
        var notification = new Notification
        {
            NotificationTemplateId = template?.NotificationTemplateId,
            NotificationType = NotificationType.Test,
            Channel = channel,
            Recipient = to,
            Subject = subject,
            Payload = NotificationPayload.Create($"TEST-{Guid.NewGuid():N}"[..17], body),
            Status = NotificationStatus.Queued,
            CreatedAt = now
        };

        _repository.Add(notification);
        await _repository.SaveAsync();

        Audit("NotificationTestSent", notification.NotificationId, userId, ipAddress, new { channel, Recipient = to, templateCode });
        await _repository.SaveAsync();

        var status = await SendOneAsync(notification.NotificationId, cancellationToken);
        return Describe(status, notification.NotificationId);
    }

    // ---------------- Helpers ----------------

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    private NotificationActionResult Describe(string? status, long id) => status switch
    {
        NotificationStatus.Sent => NotificationActionResult.Ok("Sent. See the provider answer below.", id),
        NotificationStatus.Retrying => NotificationActionResult.Fail(
            "The provider refused it. The background job will try again automatically (see the attempts below).", id),
        NotificationStatus.Failed => NotificationActionResult.Fail(
            $"The provider refused it and the attempt limit ({_settings.MaxAttempts}) is reached. Status: Failed.", id),
        _ => NotificationActionResult.Ok("The background job is already sending it. Refresh in a few seconds.", id)
    };

    private void Audit(string action, long notificationId, string userId, string? ipAddress, object values)
    {
        _repository.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = nameof(Notification),
            EntityId = notificationId.ToString(),
            NewValues = JsonSerializer.Serialize(values),
            IPAddress = ipAddress,
            CreatedAt = DateTime.Now
        });
    }

    private Dictionary<string, string?> BaseValues(Patient? patient) => new()
    {
        [NotificationPlaceholder.HospitalName] = _settings.HospitalName,
        [NotificationPlaceholder.PatientName] = patient?.FullName,
        [NotificationPlaceholder.PatientNo] = patient?.PatientNo
    };

    private Dictionary<string, string?> AppointmentValues(Appointment appointment)
    {
        var slot = appointment.ScheduleSlot;
        var dbd = slot?.DoctorBranchDepartment;
        var values = BaseValues(appointment.Patient);

        values[NotificationPlaceholder.AppointmentNo] = appointment.AppointmentNo;
        values[NotificationPlaceholder.DoctorName] = dbd?.Doctor?.FullName;
        values[NotificationPlaceholder.Department] = dbd?.BranchDepartment?.Department?.DepartmentName;
        values[NotificationPlaceholder.BranchName] = dbd?.BranchDepartment?.Branch?.BranchName;
        values[NotificationPlaceholder.BranchPhone] = dbd?.BranchDepartment?.Branch?.Phone;

        if (slot is not null)
        {
            values[NotificationPlaceholder.Date] = slot.SlotDate.ToString(NotificationRules.DateFormat, Culture);
            values[NotificationPlaceholder.Time] = slot.SlotDate.Date.Add(slot.StartTime).ToString(NotificationRules.TimeFormat, Culture);
        }

        return values;
    }

    private static string Money(decimal amount, string? currency)
        => $"{amount.ToString("N2", Culture)} {(string.IsNullOrWhiteSpace(currency) ? PaymentRules.Currency : currency)}";

    // A phone number needs at least 6 digits. Spaces and dashes are removed.
    private static string? CleanPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;

        var cleaned = new string(phone.Trim().Where(c => char.IsDigit(c) || c == '+').ToArray());
        return cleaned.Count(char.IsDigit) >= 6 && cleaned.Length <= 20 ? cleaned : null;
    }

    private static string? CleanEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;

        email = email.Trim();
        var at = email.IndexOf('@');

        return at > 0 && at < email.Length - 3 && email.IndexOf('.', at) > at + 1 && !email.Contains(' ') &&
               email.Length <= NotificationRules.MaxRecipientLength
            ? email
            : null;
    }

    private static string Cut(string? text, int max)
    {
        text ??= string.Empty;
        return text.Length > max ? text[..max] : text;
    }

    // What one queue run already has: templates, and the events that already have a message.
    private sealed class QueueContext
    {
        private readonly HashSet<string> _done;

        public QueueContext(Dictionary<string, NotificationTemplate> templates, HashSet<string> done)
        {
            Templates = templates;
            _done = done;
        }

        public Dictionary<string, NotificationTemplate> Templates { get; }
        public int Added { get; set; }

        public static string Key(string reference, string channel) => reference + "|" + channel;

        public bool Done(string reference, string channel) => _done.Contains(Key(reference, channel));
        public void MarkDone(string reference, string channel) => _done.Add(Key(reference, channel));
        public bool AllChannelsDone(string reference) => NotificationChannel.All.All(c => Done(reference, c));
    }
}
