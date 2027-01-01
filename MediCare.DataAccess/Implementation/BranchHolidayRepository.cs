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

    public Task<List<BranchHoliday>> GetActiveAsync(IReadOnlyCollection<int>? branchIds, DateTime from, DateTime to)
    {
        var query = _context.Set<BranchHoliday>().AsNoTracking()
            .Include(x => x.Branch)
            .Where(x => x.IsActive && x.HolidayDate >= from.Date && x.HolidayDate <= to.Date);

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(x => ids.Contains(x.BranchId));
        }

        return query.ToListAsync();
    }

    public Task<List<BranchHoliday>> GetForSaveAsync(IReadOnlyCollection<int> branchIds, DateTime from, DateTime to)
    {
        var ids = branchIds.ToList();

        return _context.Set<BranchHoliday>()
            .Where(x => ids.Contains(x.BranchId) && x.HolidayDate >= from.Date && x.HolidayDate <= to.Date)
            .ToListAsync();
    }

    public async Task SaveAsync(IEnumerable<BranchHoliday> newRows)
    {
        _context.Set<BranchHoliday>().AddRange(newRows);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Appointment>> GetOpenAppointmentsAsync(
        IReadOnlyCollection<int> branchIds, DateTime from, DateTime? to)
    {
        var ids = branchIds.ToList();
        var now = DateTime.Now;
        var start = from.Date < now.Date ? now.Date : from.Date;

        var query = _context.Set<Appointment>().AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.ScheduleSlot)
                .ThenInclude(s => s.DoctorBranchDepartment)
                    .ThenInclude(d => d.Doctor)
            .Include(a => a.ScheduleSlot)
                .ThenInclude(s => s.DoctorBranchDepartment)
                    .ThenInclude(d => d.BranchDepartment!)
                        .ThenInclude(bd => bd.Branch)
            .Where(a => a.IsSlotReserved &&
                        (a.Status == "Confirmed" ||
                         (a.Status == "Pending" && (a.ExpiresAt == null || a.ExpiresAt > now))) &&
                        ids.Contains(a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId) &&
                        a.ScheduleSlot.SlotDate >= start);

        if (to.HasValue)
        {
            query = query.Where(a => a.ScheduleSlot.SlotDate <= to.Value.Date);
        }

        var rows = await query.ToListAsync();

        return rows
            .Where(a => a.ScheduleSlot.SlotDate.Date.Add(a.ScheduleSlot.StartTime) > now)
            .OrderBy(a => a.ScheduleSlot.SlotDate).ThenBy(a => a.ScheduleSlot.StartTime)
            .ToList();
    }
}
