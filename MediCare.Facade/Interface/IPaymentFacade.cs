namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IPaymentFacade
{
    Task<Payment?> GetByIdAsync(long paymentId);
    Task<IEnumerable<Payment>> GetAllAsync();
    Task AddAsync(Payment entity);
    Task UpdateAsync(Payment entity);
    Task DeleteAsync(long paymentId);
}
