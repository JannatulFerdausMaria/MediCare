using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class DoctorBranchDepartmentRepository : IDoctorBranchDepartmentRepository
{
    private readonly ApplicationDbContext _context;

    public DoctorBranchDepartmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Load one assignment for editing or deactivation.
    // No Include here, so only this row is tracked and updated.
    public async Task<DoctorBranchDepartment?> GetByIdAsync(int doctorBranchDepartmentId)
    {
        return await _context.Set<DoctorBranchDepartment>()
            .FindAsync(doctorBranchDepartmentId);
    }

    // Load all assignments with Doctor, Branch and Department names for display.
    // AsNoTracking is used because this list is read-only.
    public async Task<IEnumerable<DoctorBranchDepartment>> GetAllAsync()
    {
        return await _context.Set<DoctorBranchDepartment>()
            .AsNoTracking()
            .Include(x => x.Doctor)
            .Include(x => x.BranchDepartment)
                .ThenInclude(bd => bd!.Branch)
            .Include(x => x.BranchDepartment)
                .ThenInclude(bd => bd!.Department)
            .ToListAsync();
    }

    public async Task AddAsync(DoctorBranchDepartment entity)
    {
        await _context.Set<DoctorBranchDepartment>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    // Mark only this assignment row as modified.
    // Related Doctor / BranchDepartment rows are not updated.
    public async Task UpdateAsync(DoctorBranchDepartment entity)
    {
        _context.Entry(entity).State = EntityState.Modified;
        await _context.SaveChangesAsync();
    }

    // Physical delete. Do NOT use this from the UI.
    // For user-facing deactivation, set IsActive = false and call UpdateAsync.
    public async Task DeleteAsync(int doctorBranchDepartmentId)
    {
        var entity = await _context.Set<DoctorBranchDepartment>()
            .FindAsync(doctorBranchDepartmentId);

        if (entity is not null)
        {
            _context.Set<DoctorBranchDepartment>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
