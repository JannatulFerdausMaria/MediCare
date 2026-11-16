using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class BranchWorkingHourRepository : IBranchWorkingHourRepository
{
    private readonly ApplicationDbContext _context;

    public BranchWorkingHourRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<BranchWorkingHour?> GetByIdAsync(int branchWorkingHourId)
    {
        return await _context.Set<BranchWorkingHour>().FindAsync(branchWorkingHourId);
    }

    public async Task<IEnumerable<BranchWorkingHour>> GetAllAsync()
    {
        return await _context.Set<BranchWorkingHour>().ToListAsync();
    }

    public async Task AddAsync(BranchWorkingHour entity)
    {
        await _context.Set<BranchWorkingHour>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(BranchWorkingHour entity)
    {
        _context.Set<BranchWorkingHour>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int branchWorkingHourId)
    {
        var entity = await _context.Set<BranchWorkingHour>().FindAsync(branchWorkingHourId);

        if (entity is not null)
        {
            _context.Set<BranchWorkingHour>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
