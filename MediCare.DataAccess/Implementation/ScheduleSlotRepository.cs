using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ScheduleSlotRepository : IScheduleSlotRepository
{
    private readonly ApplicationDbContext _context;

    public ScheduleSlotRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ScheduleSlot?> GetByIdAsync(long scheduleSlotId)
    {
        return await _context.Set<ScheduleSlot>().FindAsync(scheduleSlotId);
    }

    public async Task<IEnumerable<ScheduleSlot>> GetAllAsync()
    {
        return await _context.Set<ScheduleSlot>().ToListAsync();
    }

    public async Task AddAsync(ScheduleSlot entity)
    {
        await _context.Set<ScheduleSlot>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ScheduleSlot entity)
    {
        _context.Set<ScheduleSlot>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long scheduleSlotId)
    {
        var entity = await _context.Set<ScheduleSlot>().FindAsync(scheduleSlotId);

        if (entity is not null)
        {
            _context.Set<ScheduleSlot>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
