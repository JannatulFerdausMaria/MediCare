namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IQueueTokenFacade
{
    Task<QueueToken?> GetByIdAsync(long queueTokenId);
    Task<IEnumerable<QueueToken>> GetAllAsync();
    Task AddAsync(QueueToken entity);
    Task UpdateAsync(QueueToken entity);
    Task DeleteAsync(long queueTokenId);
}
