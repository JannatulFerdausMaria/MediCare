using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class NotificationDeliveryFacade : INotificationDeliveryFacade
{
    private readonly INotificationDeliveryRepository _repository;

    public NotificationDeliveryFacade(INotificationDeliveryRepository repository)
    {
        _repository = repository;
    }

    public Task<NotificationDelivery?> GetByIdAsync(long notificationDeliveryId)
    {
        return _repository.GetByIdAsync(notificationDeliveryId);
    }

    public Task<IEnumerable<NotificationDelivery>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(NotificationDelivery entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(NotificationDelivery entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long notificationDeliveryId)
    {
        return _repository.DeleteAsync(notificationDeliveryId);
    }
}
