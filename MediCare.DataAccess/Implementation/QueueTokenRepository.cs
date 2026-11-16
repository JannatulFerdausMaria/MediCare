using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class QueueTokenRepository : IQueueTokenRepository
{
    private readonly ApplicationDbContext _context;

    public QueueTokenRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<QueueToken?> GetByIdAsync(long queueTokenId)
    {
        return await _context.Set<QueueToken>().FindAsync(queueTokenId);
    }

    public async Task<IEnumerable<QueueToken>> GetAllAsync()
    {
        return await _context.Set<QueueToken>().ToListAsync();
    }

    public async Task AddAsync(QueueToken entity)
    {
        await _context.Set<QueueToken>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(QueueToken entity)
    {
        _context.Set<QueueToken>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long queueTokenId)
    {
        var entity = await _context.Set<QueueToken>().FindAsync(queueTokenId);

        if (entity is not null)
        {
            _context.Set<QueueToken>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
