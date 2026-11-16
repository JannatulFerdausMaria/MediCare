using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class QueueTokenFacade : IQueueTokenFacade
{
    private readonly IQueueTokenRepository _repository;

    public QueueTokenFacade(IQueueTokenRepository repository)
    {
        _repository = repository;
    }

    public Task<QueueToken?> GetByIdAsync(long queueTokenId)
    {
        return _repository.GetByIdAsync(queueTokenId);
    }

    public Task<IEnumerable<QueueToken>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(QueueToken entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(QueueToken entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long queueTokenId)
    {
        return _repository.DeleteAsync(queueTokenId);
    }
}
