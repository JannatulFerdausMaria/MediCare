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

    public async Task<Department?> GetByIdAsync(int departmentId)
    {
        return await _context.Set<Department>().FindAsync(departmentId);
    }

    public async Task<IEnumerable<Department>> GetAllAsync()
    {
        return await _context.Set<Department>().ToListAsync();
    }

    public async Task AddAsync(Department entity)
    {
        await _context.Set<Department>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Department entity)
    {
        _context.Set<Department>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int departmentId)
    {
        var entity = await _context.Set<Department>().FindAsync(departmentId);

        if (entity is not null)
        {
            _context.Set<Department>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
