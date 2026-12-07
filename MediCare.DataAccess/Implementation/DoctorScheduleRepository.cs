using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class DoctorScheduleRepository : IDoctorScheduleRepository
{
    private readonly ApplicationDbContext _context;

    public DoctorScheduleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Base query for read-only lists: loads Doctor, Branch and Department names.
    private IQueryable<DoctorSchedule> QueryWithDetails()
    {
        return _context.Set<DoctorSchedule>()
            .AsNoTracking()
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.Doctor)
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.BranchDepartment!)
                    .ThenInclude(bd => bd.Branch)
            .Include(x => x.DoctorBranchDepartment)
                .ThenInclude(a => a.BranchDepartment!)
                    .ThenInclude(bd => bd.Department);
    }

    // Load one schedule for editing. No Include, so only this row is tracked.
    public async Task<DoctorSchedule?> GetByIdAsync(int doctorScheduleId)
    {
        return await _context.Set<DoctorSchedule>().FindAsync(doctorScheduleId);
    }

    public async Task<IEnumerable<DoctorSchedule>> GetAllAsync()
    {
        return await QueryWithDetails().ToListAsync();
    }

    public async Task<IEnumerable<DoctorSchedule>> GetActiveByAssignmentAsync(int doctorBranchDepartmentId)
    {
        return await QueryWithDetails()
            .Where(x => x.IsActive && x.DoctorBranchDepartmentId == doctorBranchDepartmentId)
            .ToListAsync();
    }

    public async Task<IEnumerable<DoctorSchedule>> GetActiveByDoctorAsync(int doctorId)
    {
        return await QueryWithDetails()
            .Where(x => x.IsActive && x.DoctorBranchDepartment.DoctorId == doctorId)
            .ToListAsync();
    }

    public async Task AddAsync(DoctorSchedule entity)
    {
        await _context.Set<DoctorSchedule>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    // Mark only this schedule row as modified (related rows are not touched).
    public async Task UpdateAsync(DoctorSchedule entity)
    {
        _context.Entry(entity).State = EntityState.Modified;
        await _context.SaveChangesAsync();
    }

    // Physical delete. Do NOT use this from the UI.
    // For user-facing deactivation, set IsActive = false and call UpdateAsync.
    public async Task DeleteAsync(int doctorScheduleId)
    {
        var entity = await _context.Set<DoctorSchedule>().FindAsync(doctorScheduleId);

        if (entity is not null)
        {
            _context.Set<DoctorSchedule>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
