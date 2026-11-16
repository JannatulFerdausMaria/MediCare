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
}
