using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(long paymentId);
    Task<IEnumerable<Payment>> GetAllAsync();
    Task AddAsync(Payment entity);
    Task UpdateAsync(Payment entity);
    Task DeleteAsync(long paymentId);
}
