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

    // ---- Payment & Refund module (Task 11) ----

    // The event already saved for this provider + event id, or null (read-only).
    Task<WebhookEvent?> FindAsync(string providerName, string eventId);

    // Newest events first (gateway log on the Payments screen).
    Task<List<WebhookEvent>> GetRecentAsync(int count);

    // Adds a row (saved by IInvoiceRepository.SaveAsync / SaveAsync).
    void Add(WebhookEvent webhookEvent);

    Task SaveAsync();
}
