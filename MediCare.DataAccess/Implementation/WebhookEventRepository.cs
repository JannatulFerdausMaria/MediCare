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
