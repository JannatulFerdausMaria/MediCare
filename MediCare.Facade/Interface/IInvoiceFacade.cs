namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IInvoiceFacade
{
    Task<Invoice?> GetByIdAsync(long invoiceId);
    Task<IEnumerable<Invoice>> GetAllAsync();
    Task AddAsync(Invoice entity);
    Task UpdateAsync(Invoice entity);
    Task DeleteAsync(long invoiceId);
}
