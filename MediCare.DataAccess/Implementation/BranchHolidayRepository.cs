using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class BranchHolidayRepository : IBranchHolidayRepository
{
    private readonly ApplicationDbContext _context;

    public BranchHolidayRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<BranchHoliday?> GetByIdAsync(int branchHolidayId)
    {
        return await _context.Set<BranchHoliday>().FindAsync(branchHolidayId);
    }

    public async Task<IEnumerable<BranchHoliday>> GetAllAsync()
    {
        return await _context.Set<BranchHoliday>().ToListAsync();
    }

    public async Task AddAsync(BranchHoliday entity)
    {
        await _context.Set<BranchHoliday>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(BranchHoliday entity)
    {
        _context.Set<BranchHoliday>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int branchHolidayId)
    {
        var entity = await _context.Set<BranchHoliday>().FindAsync(branchHolidayId);

        if (entity is not null)
        {
            _context.Set<BranchHoliday>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
