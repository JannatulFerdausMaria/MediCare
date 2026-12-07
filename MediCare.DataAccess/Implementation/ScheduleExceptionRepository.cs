using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ScheduleExceptionRepository : IScheduleExceptionRepository
{
    private readonly ApplicationDbContext _context;

    public ScheduleExceptionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Load one exception for approve / reject / cancel. Only this row is tracked.
    public async Task<ScheduleException?> GetByIdAsync(int scheduleExceptionId)
    {
        return await _context.Set<ScheduleException>().FindAsync(scheduleExceptionId);
    }

    // Read-only list with Doctor, Branch, Department and approver for display.
    public async Task<IEnumerable<ScheduleException>> GetAllAsync()
    {
        return await _context.Set<ScheduleException>()
            .AsNoTracking()
            .Include(x => x.ApprovedByUser)
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.Doctor)
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.BranchDepartment!)
                    .ThenInclude(bd => bd.Branch)
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.BranchDepartment!)
                    .ThenInclude(bd => bd.Department)
            .ToListAsync();
    }

    public async Task<IEnumerable<ScheduleException>> GetByAssignmentInRangeAsync(
        int doctorBranchDepartmentId, DateTime fromDate, DateTime toDate)
    {
        var from = fromDate.Date;
        var to = toDate.Date;

        return await _context.Set<ScheduleException>()
            .AsNoTracking()
            .Where(x => x.DoctorBranchDepartmentId == doctorBranchDepartmentId
                        && x.StartDate <= to
                        && x.EndDate >= from)
            .ToListAsync();
    }

    public async Task AddAsync(ScheduleException entity)
    {
        await _context.Set<ScheduleException>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ScheduleException entity)
    {
        _context.Entry(entity).State = EntityState.Modified;
        await _context.SaveChangesAsync();
    }

    // Physical delete. Do NOT use this from the UI. Use Status = Cancelled instead.
    public async Task DeleteAsync(int scheduleExceptionId)
    {
        var entity = await _context.Set<ScheduleException>().FindAsync(scheduleExceptionId);

        if (entity is not null)
        {
            _context.Set<ScheduleException>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
