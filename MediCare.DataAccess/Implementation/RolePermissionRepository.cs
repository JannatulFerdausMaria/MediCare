using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class RolePermissionRepository : IRolePermissionRepository
{
    private readonly ApplicationDbContext _context;

    public RolePermissionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RolePermission?> GetByIdAsync(int rolePermissionId)
    {
        return await _context.Set<RolePermission>().FindAsync(rolePermissionId);
    }

    public async Task<IEnumerable<RolePermission>> GetAllAsync()
    {
        return await _context.Set<RolePermission>().ToListAsync();
    }

    public async Task AddAsync(RolePermission entity)
    {
        await _context.Set<RolePermission>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(RolePermission entity)
    {
        _context.Set<RolePermission>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int rolePermissionId)
    {
        var entity = await _context.Set<RolePermission>().FindAsync(rolePermissionId);

        if (entity is not null)
        {
            _context.Set<RolePermission>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
