using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class UserClaimRepository : IUserClaimRepository
{
    private readonly ApplicationDbContext _context;

    public UserClaimRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserClaim?> GetByIdAsync(int id)
    {
        return await _context.Set<UserClaim>().FindAsync(id);
    }

    public async Task<IEnumerable<UserClaim>> GetAllAsync()
    {
        return await _context.Set<UserClaim>().ToListAsync();
    }

    public async Task AddAsync(UserClaim entity)
    {
        await _context.Set<UserClaim>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(UserClaim entity)
    {
        _context.Set<UserClaim>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _context.Set<UserClaim>().FindAsync(id);

        if (entity is not null)
        {
            _context.Set<UserClaim>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
