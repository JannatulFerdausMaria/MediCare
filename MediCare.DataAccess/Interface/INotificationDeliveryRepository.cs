using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface INotificationDeliveryRepository
{
    Task<NotificationDelivery?> GetByIdAsync(long notificationDeliveryId);
    Task<IEnumerable<NotificationDelivery>> GetAllAsync();
    Task AddAsync(NotificationDelivery entity);
    Task UpdateAsync(NotificationDelivery entity);
    Task DeleteAsync(long notificationDeliveryId);
}
