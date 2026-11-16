using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class FeedbackRepository : IFeedbackRepository
{
    private readonly ApplicationDbContext _context;

    public FeedbackRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Feedback?> GetByIdAsync(long feedbackId)
    {
        return await _context.Set<Feedback>().FindAsync(feedbackId);
    }

    public async Task<IEnumerable<Feedback>> GetAllAsync()
    {
        return await _context.Set<Feedback>().ToListAsync();
    }

    public async Task AddAsync(Feedback entity)
    {
        await _context.Set<Feedback>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Feedback entity)
    {
        _context.Set<Feedback>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long feedbackId)
    {
        var entity = await _context.Set<Feedback>().FindAsync(feedbackId);

        if (entity is not null)
        {
            _context.Set<Feedback>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
