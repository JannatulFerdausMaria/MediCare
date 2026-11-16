using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class RefundFacade : IRefundFacade
{
    private readonly IRefundRepository _repository;

    public RefundFacade(IRefundRepository repository)
    {
        _repository = repository;
    }

    public Task<Refund?> GetByIdAsync(long refundId)
    {
        return _repository.GetByIdAsync(refundId);
    }

    public Task<IEnumerable<Refund>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Refund entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Refund entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long refundId)
    {
        return _repository.DeleteAsync(refundId);
    }
}
