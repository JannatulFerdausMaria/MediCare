using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class VitalSignRepository : IVitalSignRepository
{
    private readonly ApplicationDbContext _context;

    public VitalSignRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<VitalSign?> GetByIdAsync(long vitalSignId)
    {
        return await _context.Set<VitalSign>().FindAsync(vitalSignId);
    }

    public async Task<IEnumerable<VitalSign>> GetAllAsync()
    {
        return await _context.Set<VitalSign>().ToListAsync();
    }

    public async Task AddAsync(VitalSign entity)
    {
        await _context.Set<VitalSign>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(VitalSign entity)
    {
        _context.Set<VitalSign>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long vitalSignId)
    {
        var entity = await _context.Set<VitalSign>().FindAsync(vitalSignId);

        if (entity is not null)
        {
            _context.Set<VitalSign>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
