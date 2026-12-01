using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class BranchDepartmentRepository : IBranchDepartmentRepository
{
    private readonly ApplicationDbContext _context;

    public BranchDepartmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }


    public async Task<BranchDepartment?> GetByIdAsync(int branchDepartmentId)
    {
        return await _context.Set<BranchDepartment>()
            .Include(x => x.Branch)
            .Include(x => x.Department)
            .FirstOrDefaultAsync(x => x.BranchDepartmentId == branchDepartmentId);
    }

    public async Task<IEnumerable<BranchDepartment>> GetAllAsync()
    {
        return await _context.Set<BranchDepartment>()
            .Include(x => x.Branch)
            .Include(x => x.Department)
            .ToListAsync();
    }

    public async Task AddAsync(BranchDepartment entity)
    {
        await _context.Set<BranchDepartment>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(BranchDepartment entity)
    {
        _context.Set<BranchDepartment>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int branchDepartmentId)
    {
        var entity = await _context.Set<BranchDepartment>().FindAsync(branchDepartmentId);

        if (entity is not null)
        {
            _context.Set<BranchDepartment>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
