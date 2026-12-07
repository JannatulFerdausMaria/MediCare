using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface INotificationTemplateRepository
{
    Task<NotificationTemplate?> GetByIdAsync(int notificationTemplateId);
    Task<IEnumerable<NotificationTemplate>> GetAllAsync();
    Task AddAsync(NotificationTemplate entity);
    Task UpdateAsync(NotificationTemplate entity);
    Task DeleteAsync(int notificationTemplateId);

    // ---- SMS & Email Notification (Task 12) ----

    Task<NotificationTemplate?> GetByCodeAsync(string templateCode);
    Task<List<NotificationTemplate>> GetAllOrderedAsync();
    Task<List<string>> GetAllCodesAsync();

    // Adds without saving.
    void Add(NotificationTemplate entity);
    void Add(AuditLog log);
    Task SaveAsync();
}
