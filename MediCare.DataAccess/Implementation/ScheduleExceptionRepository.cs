using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ScheduleExceptionRepository : IScheduleExceptionRepository
{
    private readonly ApplicationDbContext _context;

    public ScheduleExceptionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ScheduleException?> GetByIdAsync(int scheduleExceptionId)
    {
        return await _context.Set<ScheduleException>().FindAsync(scheduleExceptionId);
    }

    public async Task<IEnumerable<ScheduleException>> GetAllAsync()
    {
        return await _context.Set<ScheduleException>().ToListAsync();
    }

    public async Task AddAsync(ScheduleException entity)
    {
        await _context.Set<ScheduleException>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ScheduleException entity)
    {
        _context.Set<ScheduleException>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int scheduleExceptionId)
    {
        var entity = await _context.Set<ScheduleException>().FindAsync(scheduleExceptionId);

        if (entity is not null)
        {
            _context.Set<ScheduleException>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
