using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class UserTokenRepository : IUserTokenRepository
{
    private readonly ApplicationDbContext _context;

    public UserTokenRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserToken?> GetByIdAsync(string userId, string loginProvider, string name)
    {
        return await _context.Set<UserToken>().FindAsync(userId, loginProvider, name);
    }

    public async Task<IEnumerable<UserToken>> GetAllAsync()
    {
        return await _context.Set<UserToken>().ToListAsync();
    }

    public async Task AddAsync(UserToken entity)
    {
        await _context.Set<UserToken>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(UserToken entity)
    {
        _context.Set<UserToken>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string userId, string loginProvider, string name)
    {
        var entity = await _context.Set<UserToken>().FindAsync(userId, loginProvider, name);

        if (entity is not null)
        {
            _context.Set<UserToken>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
