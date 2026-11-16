using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class NotificationRepository : INotificationRepository
{
    private readonly ApplicationDbContext _context;

    public NotificationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Notification?> GetByIdAsync(long notificationId)
    {
        return await _context.Set<Notification>().FindAsync(notificationId);
    }

    public async Task<IEnumerable<Notification>> GetAllAsync()
    {
        return await _context.Set<Notification>().ToListAsync();
    }

    public async Task AddAsync(Notification entity)
    {
        await _context.Set<Notification>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Notification entity)
    {
        _context.Set<Notification>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long notificationId)
    {
        var entity = await _context.Set<Notification>().FindAsync(notificationId);

        if (entity is not null)
        {
            _context.Set<Notification>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
