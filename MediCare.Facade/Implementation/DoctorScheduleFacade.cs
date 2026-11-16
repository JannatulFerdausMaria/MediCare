using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class DoctorScheduleFacade : IDoctorScheduleFacade
{
    private readonly IDoctorScheduleRepository _repository;

    public DoctorScheduleFacade(IDoctorScheduleRepository repository)
    {
        _repository = repository;
    }

    public Task<DoctorSchedule?> GetByIdAsync(int doctorScheduleId)
    {
        return _repository.GetByIdAsync(doctorScheduleId);
    }

    public Task<IEnumerable<DoctorSchedule>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(DoctorSchedule entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(DoctorSchedule entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int doctorScheduleId)
    {
        return _repository.DeleteAsync(doctorScheduleId);
    }
}
