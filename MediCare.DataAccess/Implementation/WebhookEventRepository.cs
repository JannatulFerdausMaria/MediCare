using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class WebhookEventRepository : IWebhookEventRepository
{
    private readonly ApplicationDbContext _context;

    public WebhookEventRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<WebhookEvent?> GetByIdAsync(long webhookEventId)
    {
        return await _context.Set<WebhookEvent>().FindAsync(webhookEventId);
    }

    public async Task<IEnumerable<WebhookEvent>> GetAllAsync()
    {
        return await _context.Set<WebhookEvent>().ToListAsync();
    }

    public async Task AddAsync(WebhookEvent entity)
    {
        await _context.Set<WebhookEvent>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(WebhookEvent entity)
    {
        _context.Set<WebhookEvent>().Update(entity);
        await _context.SaveChangesAsync();
    }

    // ---------------- Payment & Refund module (Task 11) ----------------

    public async Task<WebhookEvent?> FindAsync(string providerName, string eventId)
    {
        return await _context.Set<WebhookEvent>()
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.ProviderName == providerName && e.EventId == eventId);
    }

    public async Task<List<WebhookEvent>> GetRecentAsync(int count)
    {
        return await _context.Set<WebhookEvent>()
            .AsNoTracking()
            .OrderByDescending(e => e.WebhookEventId)
            .Take(count)
            .ToListAsync();
    }

    public void Add(WebhookEvent webhookEvent) => _context.Set<WebhookEvent>().Add(webhookEvent);

    public Task SaveAsync() => _context.SaveChangesAsync();

    public async Task DeleteAsync(long webhookEventId)
    {
        var entity = await _context.Set<WebhookEvent>().FindAsync(webhookEventId);

        if (entity is not null)
        {
            _context.Set<WebhookEvent>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
