using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class NotificationTemplateFacade : INotificationTemplateFacade
{
    private readonly INotificationTemplateRepository _repository;

    public NotificationTemplateFacade(INotificationTemplateRepository repository)
    {
        _repository = repository;
    }

    public Task<NotificationTemplate?> GetByIdAsync(int notificationTemplateId)
    {
        return _repository.GetByIdAsync(notificationTemplateId);
    }

    public Task<IEnumerable<NotificationTemplate>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(NotificationTemplate entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(NotificationTemplate entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int notificationTemplateId)
    {
        return _repository.DeleteAsync(notificationTemplateId);
    }
}
