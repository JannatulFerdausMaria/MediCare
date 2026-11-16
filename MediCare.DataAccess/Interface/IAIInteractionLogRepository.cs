using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IAIInteractionLogRepository
{
    Task<AIInteractionLog?> GetByIdAsync(long aIInteractionLogId);
    Task<IEnumerable<AIInteractionLog>> GetAllAsync();
    Task AddAsync(AIInteractionLog entity);
    Task UpdateAsync(AIInteractionLog entity);
    Task DeleteAsync(long aIInteractionLogId);
}
