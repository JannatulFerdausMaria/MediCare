using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _context;

    public AuditLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AuditLog?> GetByIdAsync(long auditLogId)
    {
        return await _context.Set<AuditLog>().FindAsync(auditLogId);
    }

    public async Task<IEnumerable<AuditLog>> GetAllAsync()
    {
        return await _context.Set<AuditLog>().ToListAsync();
    }

    public async Task AddAsync(AuditLog entity)
    {
        await _context.Set<AuditLog>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AuditLog entity)
    {
        _context.Set<AuditLog>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long auditLogId)
    {
        var entity = await _context.Set<AuditLog>().FindAsync(auditLogId);

        if (entity is not null)
        {
            _context.Set<AuditLog>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
