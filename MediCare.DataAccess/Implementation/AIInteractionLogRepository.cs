using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class AIInteractionLogRepository : IAIInteractionLogRepository
{
    private readonly ApplicationDbContext _context;

    public AIInteractionLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AIInteractionLog?> GetByIdAsync(long aIInteractionLogId)
    {
        return await _context.Set<AIInteractionLog>().FindAsync(aIInteractionLogId);
    }

    public async Task<IEnumerable<AIInteractionLog>> GetAllAsync()
    {
        return await _context.Set<AIInteractionLog>().ToListAsync();
    }

    public async Task AddAsync(AIInteractionLog entity)
    {
        await _context.Set<AIInteractionLog>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AIInteractionLog entity)
    {
        _context.Set<AIInteractionLog>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long aIInteractionLogId)
    {
        var entity = await _context.Set<AIInteractionLog>().FindAsync(aIInteractionLogId);

        if (entity is not null)
        {
            _context.Set<AIInteractionLog>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
