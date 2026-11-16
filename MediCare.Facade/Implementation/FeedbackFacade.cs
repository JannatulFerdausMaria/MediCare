using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class FeedbackFacade : IFeedbackFacade
{
    private readonly IFeedbackRepository _repository;

    public FeedbackFacade(IFeedbackRepository repository)
    {
        _repository = repository;
    }

    public Task<Feedback?> GetByIdAsync(long feedbackId)
    {
        return _repository.GetByIdAsync(feedbackId);
    }

    public Task<IEnumerable<Feedback>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Feedback entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Feedback entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long feedbackId)
    {
        return _repository.DeleteAsync(feedbackId);
    }
}
