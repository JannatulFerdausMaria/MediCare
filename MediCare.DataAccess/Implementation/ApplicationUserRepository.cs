using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ApplicationUserRepository : IApplicationUserRepository
{
    private readonly ApplicationDbContext _context;

    public ApplicationUserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ApplicationUser?> GetByIdAsync(string id)
    {
        return await _context.Set<ApplicationUser>().FindAsync(id);
    }

    public async Task<IEnumerable<ApplicationUser>> GetAllAsync()
    {
        return await _context.Set<ApplicationUser>().ToListAsync();
    }

    public async Task AddAsync(ApplicationUser entity)
    {
        await _context.Set<ApplicationUser>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ApplicationUser entity)
    {
        _context.Set<ApplicationUser>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string id)
    {
        var entity = await _context.Set<ApplicationUser>().FindAsync(id);

        if (entity is not null)
        {
            _context.Set<ApplicationUser>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
