using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class UserLoginRepository : IUserLoginRepository
{
    private readonly ApplicationDbContext _context;

    public UserLoginRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserLogin?> GetByIdAsync(string loginProvider, string providerKey)
    {
        return await _context.Set<UserLogin>().FindAsync(loginProvider, providerKey);
    }

    public async Task<IEnumerable<UserLogin>> GetAllAsync()
    {
        return await _context.Set<UserLogin>().ToListAsync();
    }

    public async Task AddAsync(UserLogin entity)
    {
        await _context.Set<UserLogin>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(UserLogin entity)
    {
        _context.Set<UserLogin>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string loginProvider, string providerKey)
    {
        var entity = await _context.Set<UserLogin>().FindAsync(loginProvider, providerKey);

        if (entity is not null)
        {
            _context.Set<UserLogin>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
