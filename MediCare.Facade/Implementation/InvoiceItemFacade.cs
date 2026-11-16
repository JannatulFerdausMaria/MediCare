using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class InvoiceItemFacade : IInvoiceItemFacade
{
    private readonly IInvoiceItemRepository _repository;

    public InvoiceItemFacade(IInvoiceItemRepository repository)
    {
        _repository = repository;
    }

    public Task<InvoiceItem?> GetByIdAsync(long invoiceItemId)
    {
        return _repository.GetByIdAsync(invoiceItemId);
    }

    public Task<IEnumerable<InvoiceItem>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(InvoiceItem entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(InvoiceItem entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long invoiceItemId)
    {
        return _repository.DeleteAsync(invoiceItemId);
    }
}
