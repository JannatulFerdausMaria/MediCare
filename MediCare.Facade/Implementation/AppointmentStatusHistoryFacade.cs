using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class AppointmentStatusHistoryFacade : IAppointmentStatusHistoryFacade
{
    private readonly IAppointmentStatusHistoryRepository _repository;

    public AppointmentStatusHistoryFacade(IAppointmentStatusHistoryRepository repository)
    {
        _repository = repository;
    }

    public Task<AppointmentStatusHistory?> GetByIdAsync(long appointmentStatusHistoryId)
    {
        return _repository.GetByIdAsync(appointmentStatusHistoryId);
    }

    public Task<IEnumerable<AppointmentStatusHistory>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(AppointmentStatusHistory entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(AppointmentStatusHistory entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long appointmentStatusHistoryId)
    {
        return _repository.DeleteAsync(appointmentStatusHistoryId);
    }
}
