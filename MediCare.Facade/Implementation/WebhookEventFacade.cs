using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class WebhookEventFacade : IWebhookEventFacade
{
    private readonly IWebhookEventRepository _repository;

    public WebhookEventFacade(IWebhookEventRepository repository)
    {
        _repository = repository;
    }

    public Task<WebhookEvent?> GetByIdAsync(long webhookEventId)
    {
        return _repository.GetByIdAsync(webhookEventId);
    }

    public Task<IEnumerable<WebhookEvent>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(WebhookEvent entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(WebhookEvent entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long webhookEventId)
    {
        return _repository.DeleteAsync(webhookEventId);
    }
}
