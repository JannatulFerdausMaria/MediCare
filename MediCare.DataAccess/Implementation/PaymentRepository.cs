using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class PaymentRepository : IPaymentRepository
{
    private readonly ApplicationDbContext _context;

    public PaymentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Payment?> GetByIdAsync(long paymentId)
    {
        return await _context.Set<Payment>().FindAsync(paymentId);
    }

    public async Task<IEnumerable<Payment>> GetAllAsync()
    {
        return await _context.Set<Payment>().ToListAsync();
    }

    public async Task AddAsync(Payment entity)
    {
        await _context.Set<Payment>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Payment entity)
    {
        _context.Set<Payment>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long paymentId)
    {
        var entity = await _context.Set<Payment>().FindAsync(paymentId);

        if (entity is not null)
        {
            _context.Set<Payment>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
