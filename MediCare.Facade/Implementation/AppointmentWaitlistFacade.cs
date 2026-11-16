using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class AppointmentWaitlistFacade : IAppointmentWaitlistFacade
{
    private readonly IAppointmentWaitlistRepository _repository;

    public AppointmentWaitlistFacade(IAppointmentWaitlistRepository repository)
    {
        _repository = repository;
    }

    public Task<AppointmentWaitlist?> GetByIdAsync(long appointmentWaitlistId)
    {
        return _repository.GetByIdAsync(appointmentWaitlistId);
    }

    public Task<IEnumerable<AppointmentWaitlist>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(AppointmentWaitlist entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(AppointmentWaitlist entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long appointmentWaitlistId)
    {
        return _repository.DeleteAsync(appointmentWaitlistId);
    }
}
