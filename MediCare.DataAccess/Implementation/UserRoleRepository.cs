using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class UserRoleRepository : IUserRoleRepository
{
    private readonly ApplicationDbContext _context;

    public UserRoleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserRole?> GetByIdAsync(string userId, string roleId)
    {
        return await _context.Set<UserRole>().FindAsync(userId, roleId);
    }

    public async Task<IEnumerable<UserRole>> GetAllAsync()
    {
        return await _context.Set<UserRole>().ToListAsync();
    }

    public async Task AddAsync(UserRole entity)
    {
        await _context.Set<UserRole>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(UserRole entity)
    {
        _context.Set<UserRole>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string userId, string roleId)
    {
        var entity = await _context.Set<UserRole>().FindAsync(userId, roleId);

        if (entity is not null)
        {
            _context.Set<UserRole>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
