using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class BranchRepository : IBranchRepository
{
    private readonly ApplicationDbContext _context;

    public BranchRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Branch?> GetByIdAsync(int branchId)
    {
        return await _context.Set<Branch>().FindAsync(branchId);
    }

    public async Task<IEnumerable<Branch>> GetAllAsync()
    {
        return await _context.Set<Branch>().ToListAsync();
    }

    public async Task AddAsync(Branch entity)
    {
        await _context.Set<Branch>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Branch entity)
    {
        _context.Set<Branch>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int branchId)
    {
        var entity = await _context.Set<Branch>().FindAsync(branchId);

        if (entity is not null)
        {
            _context.Set<Branch>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
