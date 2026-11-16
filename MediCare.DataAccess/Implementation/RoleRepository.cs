using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class RoleRepository : IRoleRepository
{
    private readonly ApplicationDbContext _context;

    public RoleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Role?> GetByIdAsync(string id)
    {
        return await _context.Set<Role>().FindAsync(id);
    }

    public async Task<IEnumerable<Role>> GetAllAsync()
    {
        return await _context.Set<Role>().ToListAsync();
    }

    public async Task AddAsync(Role entity)
    {
        await _context.Set<Role>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Role entity)
    {
        _context.Set<Role>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string id)
    {
        var entity = await _context.Set<Role>().FindAsync(id);

        if (entity is not null)
        {
            _context.Set<Role>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
