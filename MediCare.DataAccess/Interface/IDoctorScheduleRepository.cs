using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IDoctorScheduleRepository
{
    Task<DoctorSchedule?> GetByIdAsync(int doctorScheduleId);
    Task<IEnumerable<DoctorSchedule>> GetAllAsync();
    Task AddAsync(DoctorSchedule entity);
    Task UpdateAsync(DoctorSchedule entity);
    Task DeleteAsync(int doctorScheduleId);
}
