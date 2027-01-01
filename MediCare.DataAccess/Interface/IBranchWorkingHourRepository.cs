using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IBranchWorkingHourRepository
{
    Task<BranchWorkingHour?> GetByIdAsync(int branchWorkingHourId);
    Task<IEnumerable<BranchWorkingHour>> GetAllAsync();
    Task AddAsync(BranchWorkingHour entity);
    Task UpdateAsync(BranchWorkingHour entity);
    Task DeleteAsync(int branchWorkingHourId);

    // Task 25: the saved days of one branch (0 to 7 rows, read-only).
    Task<List<BranchWorkingHour>> GetByBranchAsync(int branchId);

    // Task 25: saves the whole week of a branch at once. A day that is not in "week" is removed (= not set).
    Task SaveWeekAsync(int branchId, IReadOnlyCollection<BranchWorkingHour> week);

    // Task 25: active doctor schedules of a branch, with doctor and department names.
    Task<List<DoctorSchedule>> GetBranchSchedulesAsync(int branchId);
}
