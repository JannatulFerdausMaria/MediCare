using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class AIInteractionLogFacade : IAIInteractionLogFacade
{
    private readonly IAIInteractionLogRepository _repository;

    public AIInteractionLogFacade(IAIInteractionLogRepository repository)
    {
        _repository = repository;
    }

    public Task<AIInteractionLog?> GetByIdAsync(long aIInteractionLogId)
    {
        return _repository.GetByIdAsync(aIInteractionLogId);
    }

    public Task<IEnumerable<AIInteractionLog>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(AIInteractionLog entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(AIInteractionLog entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long aIInteractionLogId)
    {
        return _repository.DeleteAsync(aIInteractionLogId);
    }
}
