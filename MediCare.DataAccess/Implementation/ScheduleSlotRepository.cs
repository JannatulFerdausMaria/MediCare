using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ScheduleSlotRepository : IScheduleSlotRepository
{
    private readonly ApplicationDbContext _context;

    public ScheduleSlotRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ScheduleSlot?> GetByIdAsync(long scheduleSlotId)
    {
        return await _context.Set<ScheduleSlot>().FindAsync(scheduleSlotId);
    }

    public async Task<IEnumerable<ScheduleSlot>> GetAllAsync()
    {
        return await _context.Set<ScheduleSlot>().ToListAsync();
    }

    public async Task AddAsync(ScheduleSlot entity)
    {
        await _context.Set<ScheduleSlot>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ScheduleSlot entity)
    {
        _context.Set<ScheduleSlot>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long scheduleSlotId)
    {
        var entity = await _context.Set<ScheduleSlot>().FindAsync(scheduleSlotId);

        if (entity is not null)
        {
            _context.Set<ScheduleSlot>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<ScheduleSlot>> GetByAssignmentInRangeAsync(
        int doctorBranchDepartmentId, DateTime fromDate, DateTime toDate)
    {
        var from = fromDate.Date;
        var to = toDate.Date;

        return await _context.Set<ScheduleSlot>()
            .Where(x => x.DoctorBranchDepartmentId == doctorBranchDepartmentId &&
                        x.SlotDate >= from && x.SlotDate <= to)
            .ToListAsync();
    }

    public async Task SaveSlotsAsync(IEnumerable<ScheduleSlot> newSlots)
    {
        await _context.Set<ScheduleSlot>().AddRangeAsync(newSlots);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two users opened the same doctor's slots at the same moment and both
            // tried to create the same slot. The unique index (Doctor, Date, StartTime)
            // stopped the second insert. Forget our copies; the caller reloads.
            _context.ChangeTracker.Clear();
        }
    }

    public async Task<ScheduleSlot?> GetWithDetailsAsync(long scheduleSlotId)
    {
        return await _context.Set<ScheduleSlot>()
            .AsNoTracking()
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.Doctor)
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.BranchDepartment!)
                    .ThenInclude(bd => bd.Branch)
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.BranchDepartment!)
                    .ThenInclude(bd => bd.Department)
            .FirstOrDefaultAsync(x => x.ScheduleSlotId == scheduleSlotId);
    }
}
