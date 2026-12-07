using System.Text.Json;
using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Notification templates (FR-53): one template per message type and channel, e.g. "AppointmentConfirmed.SMS".
/// The admin can change the text, switch a template off (that message is then not sent on that channel),
/// preview it with sample data, or put the default text back.
/// </summary>
public class NotificationTemplateFacade : INotificationTemplateFacade
{
    private readonly INotificationTemplateRepository _repository;
    private readonly NotificationSettings _settings;

    public NotificationTemplateFacade(INotificationTemplateRepository repository, NotificationSettings settings)
    {
        _repository = repository;
        _settings = settings;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<NotificationTemplate?> GetByIdAsync(int notificationTemplateId) => _repository.GetByIdAsync(notificationTemplateId);
    public Task<IEnumerable<NotificationTemplate>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(NotificationTemplate entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(NotificationTemplate entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(int notificationTemplateId) => _repository.DeleteAsync(notificationTemplateId);

    // ---------------- Templates (Task 12) ----------------

    public async Task<int> EnsureDefaultsAsync()
    {
        var existing = (await _repository.GetAllCodesAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Now;
        var added = 0;

        foreach (var template in NotificationDefaultTemplates.All)
        {
            if (existing.Contains(NotificationType.TemplateCode(template.Type, template.Channel)))
            {
                continue;
            }

            _repository.Add(NotificationDefaultTemplates.ToEntity(template, now));
            added++;
        }

        if (added == 0)
        {
            return 0;
        }

        try
        {
            await _repository.SaveAsync();
            return added;
        }
        catch (DbUpdateException)
        {
            // Two app instances started together and the other one added them (unique TemplateCode). Fine.
            return 0;
        }
    }

    public Task<List<NotificationTemplate>> GetAllOrderedAsync() => _repository.GetAllOrderedAsync();

    public async Task<NotificationActionResult> SaveAsync(int notificationTemplateId, string? subject, string? body,
                                                          bool isActive, string userId, string? ipAddress)
    {
        var template = await _repository.GetByIdAsync(notificationTemplateId);

        if (template is null)
        {
            return NotificationActionResult.Fail("Template not found.");
        }

        subject = string.IsNullOrWhiteSpace(subject) ? null : subject.Trim();
        body = (body ?? string.Empty).Replace("\r\n", "\n").Trim();

        var error = Check(template.Channel, subject, body);

        if (error is not null)
        {
            return NotificationActionResult.Fail(error);
        }

        var old = new { template.Subject, template.Body, template.IsActive };

        template.Subject = template.Channel == NotificationChannel.Sms ? null : subject;
        template.Body = body;
        template.IsActive = isActive;
        template.UpdatedAt = DateTime.Now;

        _repository.Add(Audit("NotificationTemplateUpdated", template, old, userId, ipAddress));
        await _repository.SaveAsync();

        return NotificationActionResult.Ok(isActive
            ? $"Template {template.TemplateCode} saved."
            : $"Template {template.TemplateCode} saved and switched OFF: this message will not be sent by {template.Channel}.");
    }

    public async Task<NotificationActionResult> ResetToDefaultAsync(int notificationTemplateId, string userId, string? ipAddress)
    {
        var template = await _repository.GetByIdAsync(notificationTemplateId);

        if (template is null)
        {
            return NotificationActionResult.Fail("Template not found.");
        }

        var standard = NotificationDefaultTemplates.Find(template.TemplateCode);

        if (standard is null)
        {
            return NotificationActionResult.Fail("This template has no default text.");
        }

        var old = new { template.Subject, template.Body, template.IsActive };

        template.Subject = standard.Subject;
        template.Body = standard.Body;
        template.IsActive = true;
        template.UpdatedAt = DateTime.Now;

        _repository.Add(Audit("NotificationTemplateReset", template, old, userId, ipAddress));
        await _repository.SaveAsync();

        return NotificationActionResult.Ok($"Template {template.TemplateCode} is back to the default text.");
    }

    public NotificationPreview Preview(string? subject, string? body)
    {
        var values = NotificationTemplateRenderer.SampleValues(_settings.HospitalName);

        return new NotificationPreview
        {
            Subject = string.IsNullOrWhiteSpace(subject) ? null : NotificationTemplateRenderer.Render(subject, values),
            Body = NotificationTemplateRenderer.Render(body, values),
            UnknownPlaceholders = NotificationTemplateRenderer.UnknownPlaceholders(subject)
                .Concat(NotificationTemplateRenderer.UnknownPlaceholders(body))
                .Distinct()
                .ToList()
        };
    }

    // ---------------- Helpers ----------------

    private static string? Check(string channel, string? subject, string body)
    {
        if (body.Length == 0)
        {
            return "Write the message text.";
        }

        if (body.Length > NotificationRules.MaxBodyLength)
        {
            return $"Message text can be at most {NotificationRules.MaxBodyLength} characters.";
        }

        if (channel == NotificationChannel.Sms && body.Length > NotificationRules.MaxSmsLength)
        {
            return $"An SMS template can be at most {NotificationRules.MaxSmsLength} characters (3 SMS). Now: {body.Length}.";
        }

        if (channel == NotificationChannel.Email && subject is null)
        {
            return "Write the email subject.";
        }

        if (subject is { Length: > NotificationRules.MaxSubjectLength })
        {
            return $"Subject can be at most {NotificationRules.MaxSubjectLength} characters.";
        }

        var unknown = NotificationTemplateRenderer.UnknownPlaceholders(subject)
            .Concat(NotificationTemplateRenderer.UnknownPlaceholders(body))
            .Distinct()
            .ToList();

        if (unknown.Count > 0)
        {
            return "Unknown placeholder(s): " + string.Join(", ", unknown.Select(NotificationPlaceholder.Token)) +
                   ". Use only the placeholders listed on the page.";
        }

        return null;
    }

    private static AuditLog Audit(string action, NotificationTemplate template, object oldValues, string userId, string? ipAddress) => new()
    {
        UserId = userId,
        Action = action,
        EntityName = nameof(NotificationTemplate),
        EntityId = template.NotificationTemplateId.ToString(),
        OldValues = JsonSerializer.Serialize(oldValues),
        NewValues = JsonSerializer.Serialize(new { template.Subject, template.Body, template.IsActive }),
        IPAddress = ipAddress,
        CreatedAt = DateTime.Now
    };
}
