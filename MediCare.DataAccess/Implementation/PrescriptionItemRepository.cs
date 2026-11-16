using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class PrescriptionItemRepository : IPrescriptionItemRepository
{
    private readonly ApplicationDbContext _context;

    public PrescriptionItemRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PrescriptionItem?> GetByIdAsync(long prescriptionItemId)
    {
        return await _context.Set<PrescriptionItem>().FindAsync(prescriptionItemId);
    }

    public async Task<IEnumerable<PrescriptionItem>> GetAllAsync()
    {
        return await _context.Set<PrescriptionItem>().ToListAsync();
    }

    public async Task AddAsync(PrescriptionItem entity)
    {
        await _context.Set<PrescriptionItem>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(PrescriptionItem entity)
    {
        _context.Set<PrescriptionItem>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long prescriptionItemId)
    {
        var entity = await _context.Set<PrescriptionItem>().FindAsync(prescriptionItemId);

        if (entity is not null)
        {
            _context.Set<PrescriptionItem>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
