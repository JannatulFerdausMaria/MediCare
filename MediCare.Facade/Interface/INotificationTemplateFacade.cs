namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface INotificationTemplateFacade
{
    Task<NotificationTemplate?> GetByIdAsync(int notificationTemplateId);
    Task<IEnumerable<NotificationTemplate>> GetAllAsync();
    Task AddAsync(NotificationTemplate entity);
    Task UpdateAsync(NotificationTemplate entity);
    Task DeleteAsync(int notificationTemplateId);

    // ---- SMS & Email Notification (Task 12, FR-53) ----

    // Adds the default templates whose code is missing. Never changes an existing template. Returns how many were added.
    Task<int> EnsureDefaultsAsync();

    Task<List<NotificationTemplate>> GetAllOrderedAsync();

    // Saves subject / body / active. Checks lengths and unknown {{placeholders}}. Writes an AuditLog row.
    Task<NotificationActionResult> SaveAsync(int notificationTemplateId, string? subject, string? body, bool isActive,
                                             string userId, string? ipAddress);

    // Puts back the default text for this template code.
    Task<NotificationActionResult> ResetToDefaultAsync(int notificationTemplateId, string userId, string? ipAddress);

    // Fills the text with sample values.
    NotificationPreview Preview(string? subject, string? body);
}
