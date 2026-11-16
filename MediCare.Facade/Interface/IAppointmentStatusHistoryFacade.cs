namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IAppointmentStatusHistoryFacade
{
    Task<AppointmentStatusHistory?> GetByIdAsync(long appointmentStatusHistoryId);
    Task<IEnumerable<AppointmentStatusHistory>> GetAllAsync();
    Task AddAsync(AppointmentStatusHistory entity);
    Task UpdateAsync(AppointmentStatusHistory entity);
    Task DeleteAsync(long appointmentStatusHistoryId);
}
