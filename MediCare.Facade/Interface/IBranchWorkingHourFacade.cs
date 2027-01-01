namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IBranchWorkingHourFacade
{
    Task<BranchWorkingHour?> GetByIdAsync(int branchWorkingHourId);
    Task<IEnumerable<BranchWorkingHour>> GetAllAsync();
    Task AddAsync(BranchWorkingHour entity);
    Task UpdateAsync(BranchWorkingHour entity);
    Task DeleteAsync(int branchWorkingHourId);

    /// <summary>Task 25: the 7 days of a branch, Saturday first. A day with no row comes back as "Not set".</summary>
    Task<List<BranchDayHours>> GetWeekAsync(int branchId);

    /// <summary>
    /// Task 25: checks and saves the whole week. When booked appointments fall outside the new hours,
    /// nothing is saved and they are returned, unless "confirmed" is true.
    /// </summary>
    Task<BranchTimeResult> SaveWeekAsync(int branchId, List<BranchDayHours> week, bool confirmed);

    /// <summary>Task 25: doctor schedules that do not fit inside the saved hours (those slots are blocked).</summary>
    Task<List<DoctorSchedule>> GetSchedulesOutsideHoursAsync(int branchId);
}
