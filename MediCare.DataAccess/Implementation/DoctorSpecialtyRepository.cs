using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class DoctorSpecialtyRepository : IDoctorSpecialtyRepository
{
    private readonly ApplicationDbContext _context;

    public DoctorSpecialtyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DoctorSpecialty?> GetByIdAsync(int doctorId, int specialtyId)
    {
        return await _context.Set<DoctorSpecialty>().FindAsync(doctorId, specialtyId);
    }

    public async Task<IEnumerable<DoctorSpecialty>> GetAllAsync()
    {
        return await _context.Set<DoctorSpecialty>().ToListAsync();
    }

    public async Task AddAsync(DoctorSpecialty entity)
    {
        await _context.Set<DoctorSpecialty>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(DoctorSpecialty entity)
    {
        _context.Set<DoctorSpecialty>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int doctorId, int specialtyId)
    {
        var entity = await _context.Set<DoctorSpecialty>().FindAsync(doctorId, specialtyId);

        if (entity is not null)
        {
            _context.Set<DoctorSpecialty>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
