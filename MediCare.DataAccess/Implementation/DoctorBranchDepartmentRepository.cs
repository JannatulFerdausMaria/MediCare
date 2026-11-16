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

    public async Task<DoctorBranchDepartment?> GetByIdAsync(int doctorBranchDepartmentId)
    {
        return await _context.Set<DoctorBranchDepartment>().FindAsync(doctorBranchDepartmentId);
    }

    public async Task<IEnumerable<DoctorBranchDepartment>> GetAllAsync()
    {
        return await _context.Set<DoctorBranchDepartment>().ToListAsync();
    }

    public async Task AddAsync(DoctorBranchDepartment entity)
    {
        await _context.Set<DoctorBranchDepartment>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(DoctorBranchDepartment entity)
    {
        _context.Set<DoctorBranchDepartment>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int doctorBranchDepartmentId)
    {
        var entity = await _context.Set<DoctorBranchDepartment>().FindAsync(doctorBranchDepartmentId);

        if (entity is not null)
        {
            _context.Set<DoctorBranchDepartment>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
