using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IWebhookEventRepository
{
    Task<WebhookEvent?> GetByIdAsync(long webhookEventId);
    Task<IEnumerable<WebhookEvent>> GetAllAsync();
    Task AddAsync(WebhookEvent entity);
    Task UpdateAsync(WebhookEvent entity);
    Task DeleteAsync(long webhookEventId);
}
