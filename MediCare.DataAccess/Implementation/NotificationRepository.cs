using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class NotificationRepository : INotificationRepository
{
    private readonly ApplicationDbContext _context;

    public NotificationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Notification?> GetByIdAsync(long notificationId)
    {
        return await _context.Set<Notification>().FindAsync(notificationId);
    }

    public async Task<IEnumerable<Notification>> GetAllAsync()
    {
        return await _context.Set<Notification>().ToListAsync();
    }

    public async Task AddAsync(Notification entity)
    {
        await _context.Set<Notification>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Notification entity)
    {
        _context.Set<Notification>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long notificationId)
    {
        var entity = await _context.Set<Notification>().FindAsync(notificationId);

        if (entity is not null)
        {
            _context.Set<Notification>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- SMS & Email Notification (Task 12) ----------------

    public void Add(Notification entity) => _context.Notifications.Add(entity);

    public void Add(NotificationDelivery delivery) => _context.NotificationDeliveries.Add(delivery);

    public void Add(AuditLog log) => _context.AuditLogs.Add(log);

    public Task SaveAsync() => _context.SaveChangesAsync();

    public async Task<List<Notification>> SearchAsync(DateTime? date, string? status, string? channel, string? type,
                                                      string? text, int max)
    {
        var query = _context.Notifications
            .AsNoTracking()
            .Include(n => n.Patient)
            .Include(n => n.NotificationDeliveries)
            .AsQueryable();

        if (date.HasValue)
        {
            var from = date.Value.Date;
            var to = from.AddDays(1);
            query = query.Where(n => n.CreatedAt >= from && n.CreatedAt < to);
        }

        if (!string.IsNullOrEmpty(status)) query = query.Where(n => n.Status == status);
        if (!string.IsNullOrEmpty(channel)) query = query.Where(n => n.Channel == channel);
        if (!string.IsNullOrEmpty(type)) query = query.Where(n => n.NotificationType == type);

        if (!string.IsNullOrEmpty(text))
        {
            query = query.Where(n => n.Recipient.Contains(text) ||
                                     (n.Subject != null && n.Subject.Contains(text)) ||
                                     (n.Patient != null && (n.Patient.FullName.Contains(text) || n.Patient.PatientNo.Contains(text))));
        }

        return await query
            .OrderByDescending(n => n.NotificationId)
            .Take(max)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<Dictionary<string, int>> CountByStatusAsync(DateTime? since)
    {
        var query = _context.Notifications.AsNoTracking();

        if (since.HasValue)
        {
            query = query.Where(n => n.CreatedAt >= since.Value);
        }

        return await query
            .GroupBy(n => n.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
    }

    public Task<Notification?> GetDetailsAsync(long notificationId)
    {
        return _context.Notifications
            .AsNoTracking()
            .Include(n => n.Patient)
            .Include(n => n.User)
            .Include(n => n.NotificationTemplate)
            .Include(n => n.NotificationDeliveries)
            .AsSplitQuery()
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId);
    }

    public Task<List<long>> GetDueIdsAsync(DateTime now, int max)
    {
        return _context.Notifications
            .AsNoTracking()
            .Where(n => (n.Status == NotificationStatus.Queued || n.Status == NotificationStatus.Retrying) &&
                        (n.ScheduledAt == null || n.ScheduledAt <= now))
            .OrderBy(n => n.ScheduledAt ?? n.CreatedAt)
            .ThenBy(n => n.NotificationId)
            .Select(n => n.NotificationId)
            .Take(max)
            .ToListAsync();
    }

    public async Task<bool> TryClaimAsync(long notificationId, DateTime now)
    {
        // One UPDATE ... WHERE Status IN (Queued, Retrying): if two senders try at the same moment,
        // only one of them changes the row. ScheduledAt keeps the time the sending started.
        var rows = await _context.Notifications
            .Where(n => n.NotificationId == notificationId &&
                        (n.Status == NotificationStatus.Queued || n.Status == NotificationStatus.Retrying) &&
                        (n.ScheduledAt == null || n.ScheduledAt <= now))
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.Status, NotificationStatus.Sending)
                .SetProperty(n => n.ScheduledAt, (DateTime?)now));

        return rows == 1;
    }

    public async Task<(Notification? Notification, short LastAttemptNo)> GetForSendAsync(long notificationId)
    {
        var notification = await _context.Notifications
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId);

        if (notification is null)
        {
            return (null, 0);
        }

        var last = await _context.NotificationDeliveries
            .Where(d => d.NotificationId == notificationId)
            .Select(d => (short?)d.AttemptNo)
            .MaxAsync();

        return (notification, last ?? 0);
    }

    public Task SetResultAsync(long notificationId, string status, DateTime? sentAt, DateTime? scheduledAt)
    {
        return _context.Notifications
            .Where(n => n.NotificationId == notificationId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.Status, status)
                .SetProperty(n => n.SentAt, sentAt)
                .SetProperty(n => n.ScheduledAt, scheduledAt));
    }

    public Task<int> RecoverStuckAsync(DateTime olderThan, DateTime now)
    {
        return _context.Notifications
            .Where(n => n.Status == NotificationStatus.Sending && n.ScheduledAt != null && n.ScheduledAt < olderThan)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.Status, NotificationStatus.Retrying)
                .SetProperty(n => n.ScheduledAt, (DateTime?)now));
    }

    public async Task<bool> RequeueAsync(long notificationId, DateTime now)
    {
        var rows = await _context.Notifications
            .Where(n => n.NotificationId == notificationId &&
                        (n.Status == NotificationStatus.Failed || n.Status == NotificationStatus.Retrying ||
                         n.Status == NotificationStatus.Queued))
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.Status, NotificationStatus.Retrying)
                .SetProperty(n => n.ScheduledAt, (DateTime?)now));

        return rows == 1;
    }

    public async Task<bool> CancelAsync(long notificationId)
    {
        var rows = await _context.Notifications
            .Where(n => n.NotificationId == notificationId &&
                        (n.Status == NotificationStatus.Queued || n.Status == NotificationStatus.Retrying))
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Status, NotificationStatus.Cancelled));

        return rows == 1;
    }

    public async Task<List<(string Channel, string PayloadStart)>> GetRecentPayloadStartsAsync(DateTime since, int length)
    {
        var rows = await _context.Notifications
            .AsNoTracking()
            .Where(n => n.CreatedAt >= since)
            .Select(n => new { n.Channel, Start = n.Payload.Substring(0, length) })
            .ToListAsync();

        return rows.Select(r => (r.Channel, r.Start)).ToList();
    }
}
