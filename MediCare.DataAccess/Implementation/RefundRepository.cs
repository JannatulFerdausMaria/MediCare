using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class RefundRepository : IRefundRepository
{
    private readonly ApplicationDbContext _context;

    public RefundRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Refund?> GetByIdAsync(long refundId)
    {
        return await _context.Set<Refund>().FindAsync(refundId);
    }

    public async Task<IEnumerable<Refund>> GetAllAsync()
    {
        return await _context.Set<Refund>().ToListAsync();
    }

    public async Task AddAsync(Refund entity)
    {
        await _context.Set<Refund>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Refund entity)
    {
        _context.Set<Refund>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long refundId)
    {
        var entity = await _context.Set<Refund>().FindAsync(refundId);

        if (entity is not null)
        {
            _context.Set<Refund>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
