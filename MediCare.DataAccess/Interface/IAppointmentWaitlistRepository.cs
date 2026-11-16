using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IAppointmentWaitlistRepository
{
    Task<AppointmentWaitlist?> GetByIdAsync(long appointmentWaitlistId);
    Task<IEnumerable<AppointmentWaitlist>> GetAllAsync();
    Task AddAsync(AppointmentWaitlist entity);
    Task UpdateAsync(AppointmentWaitlist entity);
    Task DeleteAsync(long appointmentWaitlistId);
}
