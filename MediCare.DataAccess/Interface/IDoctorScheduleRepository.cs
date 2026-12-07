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

    // Active schedules of one doctor-branch-department assignment.
    Task<IEnumerable<DoctorSchedule>> GetActiveByAssignmentAsync(int doctorBranchDepartmentId);

    // Active schedules of one doctor in ALL branches/departments (used for overlap check).
    Task<IEnumerable<DoctorSchedule>> GetActiveByDoctorAsync(int doctorId);
}
