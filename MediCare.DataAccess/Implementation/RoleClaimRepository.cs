using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class RoleClaimRepository : IRoleClaimRepository
{
    private readonly ApplicationDbContext _context;

    public RoleClaimRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RoleClaim?> GetByIdAsync(int id)
    {
        return await _context.Set<RoleClaim>().FindAsync(id);
    }

    public async Task<IEnumerable<RoleClaim>> GetAllAsync()
    {
        return await _context.Set<RoleClaim>().ToListAsync();
    }

    public async Task AddAsync(RoleClaim entity)
    {
        await _context.Set<RoleClaim>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(RoleClaim entity)
    {
        _context.Set<RoleClaim>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _context.Set<RoleClaim>().FindAsync(id);

        if (entity is not null)
        {
            _context.Set<RoleClaim>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
