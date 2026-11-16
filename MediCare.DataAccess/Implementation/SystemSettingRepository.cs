using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class SystemSettingRepository : ISystemSettingRepository
{
    private readonly ApplicationDbContext _context;

    public SystemSettingRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SystemSetting?> GetByIdAsync(int systemSettingId)
    {
        return await _context.Set<SystemSetting>().FindAsync(systemSettingId);
    }

    public async Task<IEnumerable<SystemSetting>> GetAllAsync()
    {
        return await _context.Set<SystemSetting>().ToListAsync();
    }

    public async Task AddAsync(SystemSetting entity)
    {
        await _context.Set<SystemSetting>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(SystemSetting entity)
    {
        _context.Set<SystemSetting>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int systemSettingId)
    {
        var entity = await _context.Set<SystemSetting>().FindAsync(systemSettingId);

        if (entity is not null)
        {
            _context.Set<SystemSetting>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
