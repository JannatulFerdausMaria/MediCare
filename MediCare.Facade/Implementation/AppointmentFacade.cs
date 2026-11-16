using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class AppointmentFacade : IAppointmentFacade
{
    private readonly IAppointmentRepository _repository;

    public AppointmentFacade(IAppointmentRepository repository)
    {
        _repository = repository;
    }

    public Task<Appointment?> GetByIdAsync(long appointmentId)
    {
        return _repository.GetByIdAsync(appointmentId);
    }

    public Task<IEnumerable<Appointment>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Appointment entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Appointment entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long appointmentId)
    {
        return _repository.DeleteAsync(appointmentId);
    }
}
