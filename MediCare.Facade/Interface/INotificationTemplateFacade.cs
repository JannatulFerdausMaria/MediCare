namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface INotificationTemplateFacade
{
    Task<NotificationTemplate?> GetByIdAsync(int notificationTemplateId);
    Task<IEnumerable<NotificationTemplate>> GetAllAsync();
    Task AddAsync(NotificationTemplate entity);
    Task UpdateAsync(NotificationTemplate entity);
    Task DeleteAsync(int notificationTemplateId);
}
