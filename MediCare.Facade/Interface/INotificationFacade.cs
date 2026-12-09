namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface INotificationFacade
{
    Task<Notification?> GetByIdAsync(long notificationId);
    Task<IEnumerable<Notification>> GetAllAsync();
    Task AddAsync(Notification entity);
    Task UpdateAsync(Notification entity);
    Task DeleteAsync(long notificationId);

    // ---- SMS & Email Notification (Task 12, FR-53 to FR-55) ----

    // One background job run: recover stuck messages, queue messages for new events
    // (booking, reschedule, cancel, reminder, payment, refund, follow-up), then send what is due.
    Task<NotificationJobResult> RunJobAsync(CancellationToken cancellationToken);

    // Task 15: appsettings Notifications:Enabled AND the "Notification.Enabled" system setting.
    Task<bool> IsEnabledAsync();

    // Queues the SMS + email of one message type for a patient, using the active templates.
    // referenceKey makes it safe to call twice: the same key is never queued twice for a channel.
    // For modules built later (for example the waitlist offer). Returns how many were queued.
    Task<int> QueueForPatientAsync(string notificationType, int patientId, IDictionary<string, string?> values,
                                   string referenceKey, DateTime? scheduledAt = null);

    // Delivery log screens.
    Task<List<Notification>> SearchAsync(DateTime? date, string? status, string? channel, string? type, string? text);
    Task<Dictionary<string, int>> CountByStatusAsync(DateTime? since);
    Task<Notification?> GetDetailsAsync(long notificationId);

    // Admin actions.
    Task<NotificationActionResult> RetryNowAsync(long notificationId, string userId, string? ipAddress, CancellationToken cancellationToken);
    Task<NotificationActionResult> CancelAsync(long notificationId, string userId, string? ipAddress);
    Task<NotificationActionResult> SendTestAsync(string channel, string recipient, string? templateCode, string userId,
                                                 string? ipAddress, CancellationToken cancellationToken);

    // The message text saved in Payload.
    string ReadBody(Notification notification);
}
