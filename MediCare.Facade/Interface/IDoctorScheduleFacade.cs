namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IDoctorScheduleFacade
{
    Task<DoctorSchedule?> GetByIdAsync(int doctorScheduleId);
    Task<IEnumerable<DoctorSchedule>> GetAllAsync();
    Task AddAsync(DoctorSchedule entity);
    Task UpdateAsync(DoctorSchedule entity);
    Task DeleteAsync(int doctorScheduleId);
}
