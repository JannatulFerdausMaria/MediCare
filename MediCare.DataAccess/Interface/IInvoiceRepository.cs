using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(long invoiceId);
    Task<IEnumerable<Invoice>> GetAllAsync();
    Task AddAsync(Invoice entity);
    Task UpdateAsync(Invoice entity);
    Task DeleteAsync(long invoiceId);
}
