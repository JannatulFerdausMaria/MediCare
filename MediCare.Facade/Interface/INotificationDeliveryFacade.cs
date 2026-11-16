namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface INotificationDeliveryFacade
{
    Task<NotificationDelivery?> GetByIdAsync(long notificationDeliveryId);
    Task<IEnumerable<NotificationDelivery>> GetAllAsync();
    Task AddAsync(NotificationDelivery entity);
    Task UpdateAsync(NotificationDelivery entity);
    Task DeleteAsync(long notificationDeliveryId);
}
