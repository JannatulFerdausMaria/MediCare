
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

    // Get an active branch by ID.
    public async Task<Branch?> GetByIdAsync(int branchId)
    {
        return await _context.Branches
            .FirstOrDefaultAsync(b =>
                b.BranchId == branchId &&
                b.IsActive);
    }

    // Get all active branches.
    public async Task<IEnumerable<Branch>> GetAllAsync()
    {
        return await _context.Branches
            .Where(b => b.IsActive)
            .OrderBy(b => b.BranchName)
            .ToListAsync();
    }

    // Add a new branch.
    public async Task AddAsync(Branch entity)
    {
        entity.IsActive = true;
        entity.CreatedAt = DateTime.Now;
        entity.UpdatedAt = null;

        await _context.Branches.AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    // Update an existing branch.
    public async Task UpdateAsync(Branch entity)
    {
        entity.UpdatedAt = DateTime.Now;

        _context.Branches.Update(entity);
        await _context.SaveChangesAsync();
    }

    // Soft delete a branch.
    public async Task DeleteAsync(int branchId)
    {
        var entity = await _context.Branches
            .FirstOrDefaultAsync(b =>
                b.BranchId == branchId &&
                b.IsActive);

        if (entity != null)
        {
            entity.IsActive = false;
            entity.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
        }
    }
}
