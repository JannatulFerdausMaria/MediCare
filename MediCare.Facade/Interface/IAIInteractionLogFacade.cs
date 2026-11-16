namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IAIInteractionLogFacade
{
    Task<AIInteractionLog?> GetByIdAsync(long aIInteractionLogId);
    Task<IEnumerable<AIInteractionLog>> GetAllAsync();
    Task AddAsync(AIInteractionLog entity);
    Task UpdateAsync(AIInteractionLog entity);
    Task DeleteAsync(long aIInteractionLogId);
}
