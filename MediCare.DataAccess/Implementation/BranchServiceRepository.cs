using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class BranchServiceRepository : IBranchServiceRepository
{
    private readonly ApplicationDbContext _context;

    public BranchServiceRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<BranchService?> GetByIdAsync(int branchServiceId)
    {
        return await _context.Set<BranchService>().FindAsync(branchServiceId);
    }

    public async Task<IEnumerable<BranchService>> GetAllAsync()
    {
        return await _context.Set<BranchService>().ToListAsync();
    }

    public async Task AddAsync(BranchService entity)
    {
        await _context.Set<BranchService>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(BranchService entity)
    {
        _context.Set<BranchService>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int branchServiceId)
    {
        var entity = await _context.Set<BranchService>().FindAsync(branchServiceId);

        if (entity is not null)
        {
            _context.Set<BranchService>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- Price list (Task 10) ----------------

    public async Task<List<BranchService>> GetListAsync(int? branchId)
    {
        var query = _context.Set<BranchService>()
            .AsNoTracking()
            .Include(s => s.Branch)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(s => s.BranchId == branchId.Value);
        }

        return await query
            .OrderBy(s => s.Branch.BranchName)
            .ThenBy(s => s.ServiceName)
            .ToListAsync();
    }

    public async Task<bool> CodeExistsAsync(int branchId, string serviceCode, int exceptBranchServiceId)
    {
        return await _context.Set<BranchService>()
            .AnyAsync(s => s.BranchId == branchId &&
                           s.ServiceCode == serviceCode &&
                           s.BranchServiceId != exceptBranchServiceId);
    }
}
