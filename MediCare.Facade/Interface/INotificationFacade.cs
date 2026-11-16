namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface INotificationFacade
{
    Task<Notification?> GetByIdAsync(long notificationId);
    Task<IEnumerable<Notification>> GetAllAsync();
    Task AddAsync(Notification entity);
    Task UpdateAsync(Notification entity);
    Task DeleteAsync(long notificationId);
}
