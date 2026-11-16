using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class ScheduleExceptionFacade : IScheduleExceptionFacade
{
    private readonly IScheduleExceptionRepository _repository;

    public ScheduleExceptionFacade(IScheduleExceptionRepository repository)
    {
        _repository = repository;
    }

    public Task<ScheduleException?> GetByIdAsync(int scheduleExceptionId)
    {
        return _repository.GetByIdAsync(scheduleExceptionId);
    }

    public Task<IEnumerable<ScheduleException>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(ScheduleException entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(ScheduleException entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int scheduleExceptionId)
    {
        return _repository.DeleteAsync(scheduleExceptionId);
    }
}
