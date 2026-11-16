using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(long appointmentId);
    Task<IEnumerable<Appointment>> GetAllAsync();
    Task AddAsync(Appointment entity);
    Task UpdateAsync(Appointment entity);
    Task DeleteAsync(long appointmentId);
}
