using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class DoctorRepository : IDoctorRepository
{
    private readonly ApplicationDbContext _context;

    public DoctorRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Doctor?> GetByIdAsync(int doctorId)
    {
        return await _context.Set<Doctor>().FindAsync(doctorId);
    }

    public async Task<IEnumerable<Doctor>> GetAllAsync()
    {
        return await _context.Set<Doctor>().ToListAsync();
    }

    public async Task AddAsync(Doctor entity)
    {
        await _context.Set<Doctor>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Doctor entity)
    {
        _context.Set<Doctor>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int doctorId)
    {
        var entity = await _context.Set<Doctor>().FindAsync(doctorId);

        if (entity is not null)
        {
            _context.Set<Doctor>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
