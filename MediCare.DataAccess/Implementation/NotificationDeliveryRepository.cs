using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class NotificationDeliveryRepository : INotificationDeliveryRepository
{
    private readonly ApplicationDbContext _context;

    public NotificationDeliveryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<NotificationDelivery?> GetByIdAsync(long notificationDeliveryId)
    {
        return await _context.Set<NotificationDelivery>().FindAsync(notificationDeliveryId);
    }

    public async Task<IEnumerable<NotificationDelivery>> GetAllAsync()
    {
        return await _context.Set<NotificationDelivery>().ToListAsync();
    }

    public async Task AddAsync(NotificationDelivery entity)
    {
        await _context.Set<NotificationDelivery>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(NotificationDelivery entity)
    {
        _context.Set<NotificationDelivery>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long notificationDeliveryId)
    {
        var entity = await _context.Set<NotificationDelivery>().FindAsync(notificationDeliveryId);

        if (entity is not null)
        {
            _context.Set<NotificationDelivery>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
