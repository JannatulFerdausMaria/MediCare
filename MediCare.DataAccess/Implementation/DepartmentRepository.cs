
using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly ApplicationDbContext _context;

    public DepartmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get an active department by ID.
    public async Task<Department?> GetByIdAsync(int departmentId)
    {
        return await _context.Set<Department>()
            .FirstOrDefaultAsync(d =>
                d.DepartmentId == departmentId &&
                d.IsActive);
    }

    // Get all active departments.
    public async Task<IEnumerable<Department>> GetAllAsync()
    {
        return await _context.Set<Department>()
            .Where(d => d.IsActive)
            .OrderBy(d => d.DepartmentName)
            .ToListAsync();
    }

    // Add a new department.
    public async Task AddAsync(Department entity)
    {
        entity.IsActive = true;
        entity.CreatedAt = DateTime.Now;
        entity.UpdatedAt = null;

        await _context.Set<Department>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    // Update an existing department.
    public async Task UpdateAsync(Department entity)
    {
        entity.UpdatedAt = DateTime.Now;

        _context.Set<Department>().Update(entity);
        await _context.SaveChangesAsync();
    }

    // Soft delete a department.
    public async Task DeleteAsync(int departmentId)
    {
        var entity = await _context.Set<Department>()
            .FirstOrDefaultAsync(d =>
                d.DepartmentId == departmentId &&
                d.IsActive);

        if (entity != null)
        {
            entity.IsActive = false;
            entity.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
        }
    }
}
