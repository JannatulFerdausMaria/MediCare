using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class NotificationTemplateRepository : INotificationTemplateRepository
{
    private readonly ApplicationDbContext _context;

    public NotificationTemplateRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<NotificationTemplate?> GetByIdAsync(int notificationTemplateId)
    {
        return await _context.Set<NotificationTemplate>().FindAsync(notificationTemplateId);
    }

    public async Task<IEnumerable<NotificationTemplate>> GetAllAsync()
    {
        return await _context.Set<NotificationTemplate>().ToListAsync();
    }

    public async Task AddAsync(NotificationTemplate entity)
    {
        await _context.Set<NotificationTemplate>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(NotificationTemplate entity)
    {
        _context.Set<NotificationTemplate>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int notificationTemplateId)
    {
        var entity = await _context.Set<NotificationTemplate>().FindAsync(notificationTemplateId);

        if (entity is not null)
        {
            _context.Set<NotificationTemplate>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
