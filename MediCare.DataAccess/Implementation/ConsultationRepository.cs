using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ConsultationRepository : IConsultationRepository
{
    private readonly ApplicationDbContext _context;

    public ConsultationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Consultation?> GetByIdAsync(long consultationId)
    {
        return await _context.Set<Consultation>().FindAsync(consultationId);
    }

    public async Task<IEnumerable<Consultation>> GetAllAsync()
    {
        return await _context.Set<Consultation>().ToListAsync();
    }

    public async Task AddAsync(Consultation entity)
    {
        await _context.Set<Consultation>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Consultation entity)
    {
        _context.Set<Consultation>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long consultationId)
    {
        var entity = await _context.Set<Consultation>().FindAsync(consultationId);

        if (entity is not null)
        {
            _context.Set<Consultation>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
