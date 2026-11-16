using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class SpecialtyRepository : ISpecialtyRepository
{
    private readonly ApplicationDbContext _context;

    public SpecialtyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Specialty?> GetByIdAsync(int specialtyId)
    {
        return await _context.Set<Specialty>().FindAsync(specialtyId);
    }

    public async Task<IEnumerable<Specialty>> GetAllAsync()
    {
        return await _context.Set<Specialty>().ToListAsync();
    }

    public async Task AddAsync(Specialty entity)
    {
        await _context.Set<Specialty>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Specialty entity)
    {
        _context.Set<Specialty>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int specialtyId)
    {
        var entity = await _context.Set<Specialty>().FindAsync(specialtyId);

        if (entity is not null)
        {
            _context.Set<Specialty>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
