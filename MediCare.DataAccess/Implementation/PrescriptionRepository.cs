using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class PrescriptionRepository : IPrescriptionRepository
{
    private readonly ApplicationDbContext _context;

    public PrescriptionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Prescription?> GetByIdAsync(long prescriptionId)
    {
        return await _context.Set<Prescription>().FindAsync(prescriptionId);
    }

    public async Task<IEnumerable<Prescription>> GetAllAsync()
    {
        return await _context.Set<Prescription>().ToListAsync();
    }

    public async Task AddAsync(Prescription entity)
    {
        await _context.Set<Prescription>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Prescription entity)
    {
        _context.Set<Prescription>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long prescriptionId)
    {
        var entity = await _context.Set<Prescription>().FindAsync(prescriptionId);

        if (entity is not null)
        {
            _context.Set<Prescription>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
