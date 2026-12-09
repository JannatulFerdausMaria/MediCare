using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;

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

    // ---------------- System Configuration (Task 15) ----------------

    public async Task<List<SystemSetting>> GetAllWithUserAsync()
    {
        return await _context.Set<SystemSetting>()
            .AsNoTracking()
            .Include(s => s.UpdatedByUser)
            .OrderBy(s => s.Category)
            .ThenBy(s => s.SettingKey)
            .ToListAsync();
    }

    public async Task<SystemSetting?> GetByKeyAsync(string settingKey)
    {
        var key = settingKey.Trim().ToLower();

        return await _context.Set<SystemSetting>()
            .FirstOrDefaultAsync(s => s.SettingKey.ToLower() == key);
    }

    public async Task<Dictionary<string, string?>> GetActiveValuesAsync()
    {
        var rows = await _context.Set<SystemSetting>()
            .AsNoTracking()
            .Where(s => s.IsActive && !s.IsEncrypted)
            .Select(s => new { s.SettingKey, s.SettingValue })
            .ToListAsync();

        // Keys ignore case. If the same key is typed twice in SQL, the first one wins.
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            result.TryAdd(row.SettingKey, row.SettingValue);
        }

        return result;
    }

    public async Task<List<AuditRow>> GetHistoryAsync(int? settingId, int take)
    {
        var id = settingId?.ToString();

        var query = _context.Set<AuditLog>()
            .AsNoTracking()
            .Where(a => a.EntityName == nameof(SystemSetting));

        if (id is not null)
        {
            query = query.Where(a => a.EntityId == id);
        }

        return await query
            .OrderByDescending(a => a.AuditLogId)
            .Take(take)
            .Select(a => new AuditRow
            {
                Log = a,
                UserName = _context.Set<ApplicationUser>().Where(u => u.Id == a.UserId).Select(u => u.FullName).FirstOrDefault(),
                UserEmail = _context.Set<ApplicationUser>().Where(u => u.Id == a.UserId).Select(u => u.Email).FirstOrDefault()
            })
            .ToListAsync();
    }

    public async Task SaveAsync(SystemSetting entity, bool isNew)
    {
        if (isNew)
        {
            _context.Set<SystemSetting>().Add(entity);
        }

        await _context.SaveChangesAsync();
    }
}
