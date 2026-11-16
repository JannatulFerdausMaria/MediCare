namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IWebhookEventFacade
{
    Task<WebhookEvent?> GetByIdAsync(long webhookEventId);
    Task<IEnumerable<WebhookEvent>> GetAllAsync();
    Task AddAsync(WebhookEvent entity);
    Task UpdateAsync(WebhookEvent entity);
    Task DeleteAsync(long webhookEventId);
}
