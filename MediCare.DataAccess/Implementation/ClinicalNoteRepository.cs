using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ClinicalNoteRepository : IClinicalNoteRepository
{
    private readonly ApplicationDbContext _context;

    public ClinicalNoteRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ClinicalNote?> GetByIdAsync(long clinicalNoteId)
    {
        return await _context.Set<ClinicalNote>().FindAsync(clinicalNoteId);
    }

    public async Task<IEnumerable<ClinicalNote>> GetAllAsync()
    {
        return await _context.Set<ClinicalNote>().ToListAsync();
    }

    public async Task AddAsync(ClinicalNote entity)
    {
        await _context.Set<ClinicalNote>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ClinicalNote entity)
    {
        _context.Set<ClinicalNote>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long clinicalNoteId)
    {
        var entity = await _context.Set<ClinicalNote>().FindAsync(clinicalNoteId);

        if (entity is not null)
        {
            _context.Set<ClinicalNote>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
