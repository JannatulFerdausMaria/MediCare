using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class InvoiceItemRepository : IInvoiceItemRepository
{
    private readonly ApplicationDbContext _context;

    public InvoiceItemRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InvoiceItem?> GetByIdAsync(long invoiceItemId)
    {
        return await _context.Set<InvoiceItem>().FindAsync(invoiceItemId);
    }

    public async Task<IEnumerable<InvoiceItem>> GetAllAsync()
    {
        return await _context.Set<InvoiceItem>().ToListAsync();
    }

    public async Task AddAsync(InvoiceItem entity)
    {
        await _context.Set<InvoiceItem>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(InvoiceItem entity)
    {
        _context.Set<InvoiceItem>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long invoiceItemId)
    {
        var entity = await _context.Set<InvoiceItem>().FindAsync(invoiceItemId);

        if (entity is not null)
        {
            _context.Set<InvoiceItem>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
