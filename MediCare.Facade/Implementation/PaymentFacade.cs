using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class PaymentFacade : IPaymentFacade
{
    private readonly IPaymentRepository _repository;

    public PaymentFacade(IPaymentRepository repository)
    {
        _repository = repository;
    }

    public Task<Payment?> GetByIdAsync(long paymentId)
    {
        return _repository.GetByIdAsync(paymentId);
    }

    public Task<IEnumerable<Payment>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Payment entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Payment entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long paymentId)
    {
        return _repository.DeleteAsync(paymentId);
    }
}
