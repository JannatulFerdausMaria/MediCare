using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class NotificationFacade : INotificationFacade
{
    private readonly INotificationRepository _repository;

    public NotificationFacade(INotificationRepository repository)
    {
        _repository = repository;
    }

    public Task<Notification?> GetByIdAsync(long notificationId)
    {
        return _repository.GetByIdAsync(notificationId);
    }

    public Task<IEnumerable<Notification>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Notification entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Notification entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long notificationId)
    {
        return _repository.DeleteAsync(notificationId);
    }
}
