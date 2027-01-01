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

    public Task<List<BranchWorkingHour>> GetByBranchAsync(int branchId)
    {
        return _context.Set<BranchWorkingHour>().AsNoTracking()
            .Where(x => x.BranchId == branchId)
            .ToListAsync();
    }

    public async Task SaveWeekAsync(int branchId, IReadOnlyCollection<BranchWorkingHour> week)
    {
        var saved = await _context.Set<BranchWorkingHour>()
            .Where(x => x.BranchId == branchId)
            .ToListAsync();

        foreach (var day in week)
        {
            var row = saved.FirstOrDefault(x => x.DayOfWeek == day.DayOfWeek);

            if (row is null)
            {
                row = new BranchWorkingHour { BranchId = branchId, DayOfWeek = day.DayOfWeek };
                _context.Set<BranchWorkingHour>().Add(row);
            }

            row.OpeningTime = day.OpeningTime;
            row.ClosingTime = day.ClosingTime;
            row.IsClosed = day.IsClosed;
        }

        var removed = saved.Where(x => week.All(d => d.DayOfWeek != x.DayOfWeek));
        _context.Set<BranchWorkingHour>().RemoveRange(removed);

        // One SaveChanges = one transaction: the week is saved completely or not at all.
        await _context.SaveChangesAsync();
    }

    public Task<List<DoctorSchedule>> GetBranchSchedulesAsync(int branchId)
    {
        var today = DateTime.Today;

        return _context.Set<DoctorSchedule>().AsNoTracking()
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.Doctor)
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.BranchDepartment!)
                    .ThenInclude(bd => bd.Department)
            .Where(x => x.IsActive &&
                        x.DoctorBranchDepartment.IsActive &&
                        x.DoctorBranchDepartment.BranchDepartment!.BranchId == branchId &&
                        (x.EffectiveTo == null || x.EffectiveTo >= today))
            .ToListAsync();
    }
}
