namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IDoctorScheduleFacade
{
    Task<DoctorSchedule?> GetByIdAsync(int doctorScheduleId);
    Task<IEnumerable<DoctorSchedule>> GetAllAsync();
    Task AddAsync(DoctorSchedule entity);
    Task UpdateAsync(DoctorSchedule entity);
    Task DeleteAsync(int doctorScheduleId);

    /// <summary>
    /// Business rule check before saving a schedule (BR-02 and related rules).
    /// Returns a list of error messages. Empty list means the schedule is valid.
    /// </summary>
    Task<List<string>> ValidateAsync(DoctorSchedule schedule);

    /// <summary>
    /// Calculates the slots for one assignment for the next N days,
    /// marking slots blocked by branch holidays or approved doctor leave.
    /// </summary>
    Task<List<SlotPreviewItem>> GetSlotPreviewAsync(int doctorBranchDepartmentId, DateTime fromDate, int days);
}
