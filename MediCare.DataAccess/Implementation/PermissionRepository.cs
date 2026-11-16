using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class PermissionRepository : IPermissionRepository
{
    private readonly ApplicationDbContext _context;

    public PermissionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Permission?> GetByIdAsync(int permissionId)
    {
        return await _context.Set<Permission>().FindAsync(permissionId);
    }

    public async Task<IEnumerable<Permission>> GetAllAsync()
    {
        return await _context.Set<Permission>().ToListAsync();
    }

    public async Task AddAsync(Permission entity)
    {
        await _context.Set<Permission>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Permission entity)
    {
        _context.Set<Permission>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int permissionId)
    {
        var entity = await _context.Set<Permission>().FindAsync(permissionId);

        if (entity is not null)
        {
            _context.Set<Permission>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
