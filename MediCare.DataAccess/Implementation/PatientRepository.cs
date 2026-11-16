using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class PatientRepository : IPatientRepository
{
    private readonly ApplicationDbContext _context;

    public PatientRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Patient?> GetByIdAsync(int patientId)
    {
        return await _context.Set<Patient>().FindAsync(patientId);
    }

    public async Task<IEnumerable<Patient>> GetAllAsync()
    {
        return await _context.Set<Patient>().ToListAsync();
    }

    public async Task AddAsync(Patient entity)
    {
        await _context.Set<Patient>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Patient entity)
    {
        _context.Set<Patient>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int patientId)
    {
        var entity = await _context.Set<Patient>().FindAsync(patientId);

        if (entity is not null)
        {
            _context.Set<Patient>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
