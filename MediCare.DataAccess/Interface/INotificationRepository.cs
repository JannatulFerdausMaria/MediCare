using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(long notificationId);
    Task<IEnumerable<Notification>> GetAllAsync();
    Task AddAsync(Notification entity);
    Task UpdateAsync(Notification entity);
    Task DeleteAsync(long notificationId);

    // ---- SMS & Email Notification (Task 12) ----

    // Adds without saving (call SaveAsync once for many rows).
    void Add(Notification entity);
    void Add(NotificationDelivery delivery);
    void Add(AuditLog log);
    Task SaveAsync();

    // Delivery log screen.
    Task<List<Notification>> SearchAsync(DateTime? date, string? status, string? channel, string? type, string? text, int max);
    Task<Dictionary<string, int>> CountByStatusAsync(DateTime? since);
    Task<Notification?> GetDetailsAsync(long notificationId);

    // Background job.
    Task<List<long>> GetDueIdsAsync(DateTime now, int max);

    // Atomically moves one notification from a waiting status to "Sending" (only one sender can win).
    Task<bool> TryClaimAsync(long notificationId, DateTime now);

    // Notification (no tracking) with the number of the last attempt.
    Task<(Notification? Notification, short LastAttemptNo)> GetForSendAsync(long notificationId);

    Task SetResultAsync(long notificationId, string status, DateTime? sentAt, DateTime? scheduledAt);

    // Sending for too long (app stopped in the middle): back to Retrying.
    Task<int> RecoverStuckAsync(DateTime olderThan, DateTime now);

    // Manual actions from the log screen. Each returns false if the status did not allow it.
    Task<bool> RequeueAsync(long notificationId, DateTime now);
    Task<bool> CancelAsync(long notificationId);

    // The first characters of Payload (where the event reference is) and the channel, for notifications
    // created since the given time. Used to never queue the same event twice.
    Task<List<(string Channel, string PayloadStart)>> GetRecentPayloadStartsAsync(DateTime since, int length);
}
