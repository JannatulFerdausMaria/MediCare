using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly ApplicationDbContext _context;

    public InvoiceRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Invoice?> GetByIdAsync(long invoiceId)
    {
        return await _context.Set<Invoice>().FindAsync(invoiceId);
    }

    public async Task<IEnumerable<Invoice>> GetAllAsync()
    {
        return await _context.Set<Invoice>().ToListAsync();
    }

    public async Task AddAsync(Invoice entity)
    {
        await _context.Set<Invoice>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Invoice entity)
    {
        _context.Set<Invoice>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long invoiceId)
    {
        var entity = await _context.Set<Invoice>().FindAsync(invoiceId);

        if (entity is not null)
        {
            _context.Set<Invoice>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
