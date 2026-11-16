using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class DepartmentSpecialtyRepository : IDepartmentSpecialtyRepository
{
    private readonly ApplicationDbContext _context;

    public DepartmentSpecialtyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DepartmentSpecialty?> GetByIdAsync(int departmentId, int specialtyId)
    {
        return await _context.Set<DepartmentSpecialty>().FindAsync(departmentId, specialtyId);
    }

    public async Task<IEnumerable<DepartmentSpecialty>> GetAllAsync()
    {
        return await _context.Set<DepartmentSpecialty>().ToListAsync();
    }

    public async Task AddAsync(DepartmentSpecialty entity)
    {
        await _context.Set<DepartmentSpecialty>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(DepartmentSpecialty entity)
    {
        _context.Set<DepartmentSpecialty>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int departmentId, int specialtyId)
    {
        var entity = await _context.Set<DepartmentSpecialty>().FindAsync(departmentId, specialtyId);

        if (entity is not null)
        {
            _context.Set<DepartmentSpecialty>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
