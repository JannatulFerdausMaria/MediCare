using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IBranchHolidayRepository
{
    Task<BranchHoliday?> GetByIdAsync(int branchHolidayId);
    Task<IEnumerable<BranchHoliday>> GetAllAsync();
    Task AddAsync(BranchHoliday entity);
    Task UpdateAsync(BranchHoliday entity);
    Task DeleteAsync(int branchHolidayId);

    // Task 25: active holidays with the branch name. branchIds null = all branches.
    Task<List<BranchHoliday>> GetActiveAsync(IReadOnlyCollection<int>? branchIds, DateTime from, DateTime to);

    // Task 25: every row (also turned off) of these branches on these dates, tracked for saving.
    Task<List<BranchHoliday>> GetForSaveAsync(IReadOnlyCollection<int> branchIds, DateTime from, DateTime to);

    // Task 25: adds the new rows and saves the changed ones together.
    Task SaveAsync(IEnumerable<BranchHoliday> newRows);

    // Task 25: Pending / Confirmed appointments of these branches that have not started yet.
    Task<List<Appointment>> GetOpenAppointmentsAsync(IReadOnlyCollection<int> branchIds, DateTime from, DateTime? to);
}
