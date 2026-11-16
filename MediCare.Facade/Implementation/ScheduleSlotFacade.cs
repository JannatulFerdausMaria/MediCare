using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class ScheduleSlotFacade : IScheduleSlotFacade
{
    private readonly IScheduleSlotRepository _repository;

    public ScheduleSlotFacade(IScheduleSlotRepository repository)
    {
        _repository = repository;
    }

    public Task<ScheduleSlot?> GetByIdAsync(long scheduleSlotId)
    {
        return _repository.GetByIdAsync(scheduleSlotId);
    }

    public Task<IEnumerable<ScheduleSlot>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(ScheduleSlot entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(ScheduleSlot entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long scheduleSlotId)
    {
        return _repository.DeleteAsync(scheduleSlotId);
    }
}
