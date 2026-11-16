using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class InvoiceFacade : IInvoiceFacade
{
    private readonly IInvoiceRepository _repository;

    public InvoiceFacade(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    public Task<Invoice?> GetByIdAsync(long invoiceId)
    {
        return _repository.GetByIdAsync(invoiceId);
    }

    public Task<IEnumerable<Invoice>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Invoice entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Invoice entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long invoiceId)
    {
        return _repository.DeleteAsync(invoiceId);
    }
}
