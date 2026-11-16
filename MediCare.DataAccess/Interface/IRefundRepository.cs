using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IRefundRepository
{
    Task<Refund?> GetByIdAsync(long refundId);
    Task<IEnumerable<Refund>> GetAllAsync();
    Task AddAsync(Refund entity);
    Task UpdateAsync(Refund entity);
    Task DeleteAsync(long refundId);
}
