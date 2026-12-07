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

    public async Task<List<Patient>> SearchAsync(string text, int take)
    {
        text = (text ?? string.Empty).Trim();

        if (text.Length == 0)
        {
            return new List<Patient>();
        }

        return await _context.Set<Patient>()
            .AsNoTracking()
            .Where(p => p.IsActive &&
                        (p.FullName.Contains(text) ||
                         p.Phone.Contains(text) ||
                         p.PatientNo.Contains(text) ||
                         (p.Email != null && p.Email.Contains(text))))
            .OrderBy(p => p.FullName)
            .Take(take)
            .ToListAsync();
    }

    public async Task<List<Patient>> GetByPhoneAsync(string phone)
    {
        phone = (phone ?? string.Empty).Trim();

        return await _context.Set<Patient>()
            .AsNoTracking()
            .Where(p => p.IsActive && p.Phone == phone)
            .OrderBy(p => p.FullName)
            .ToListAsync();
    }
}
