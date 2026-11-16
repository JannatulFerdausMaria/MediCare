namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IInvoiceItemFacade
{
    Task<InvoiceItem?> GetByIdAsync(long invoiceItemId);
    Task<IEnumerable<InvoiceItem>> GetAllAsync();
    Task AddAsync(InvoiceItem entity);
    Task UpdateAsync(InvoiceItem entity);
    Task DeleteAsync(long invoiceItemId);
}
