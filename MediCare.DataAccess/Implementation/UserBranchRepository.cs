using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class UserBranchRepository : IUserBranchRepository
{
    private readonly ApplicationDbContext _context;

    public UserBranchRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserBranch?> GetByIdAsync(int userBranchId)
    {
        return await _context.Set<UserBranch>().FindAsync(userBranchId);
    }

    public async Task<IEnumerable<UserBranch>> GetAllAsync()
    {
        return await _context.Set<UserBranch>().ToListAsync();
    }

    public async Task AddAsync(UserBranch entity)
    {
        await _context.Set<UserBranch>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(UserBranch entity)
    {
        _context.Set<UserBranch>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int userBranchId)
    {
        var entity = await _context.Set<UserBranch>().FindAsync(userBranchId);

        if (entity is not null)
        {
            _context.Set<UserBranch>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
