namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IBranchHolidayFacade
{
    Task<BranchHoliday?> GetByIdAsync(int branchHolidayId);
    Task<IEnumerable<BranchHoliday>> GetAllAsync();
    Task AddAsync(BranchHoliday entity);
    Task UpdateAsync(BranchHoliday entity);
    Task DeleteAsync(int branchHolidayId);

    /// <summary>
    /// Task 25: active holidays (branchIds null = all branches) with the number of appointments still booked that day.
    /// past = false: today and later, soonest first. past = true: the last 12 months, newest first.
    /// </summary>
    Task<List<BranchHolidayRow>> GetListAsync(IReadOnlyCollection<int>? branchIds, bool past);

    /// <summary>
    /// Task 25: adds a holiday (one day or a date range) to one or more branches.
    /// When appointments are booked on those days, nothing is saved and they are returned, unless "confirmed" is true.
    /// </summary>
    Task<BranchTimeResult> AddRangeAsync(BranchHolidayInput input, bool confirmed);

    /// <summary>Task 25: changes name, date or note of one holiday (for example Eid moved by a day).</summary>
    Task<BranchTimeResult> EditAsync(int branchHolidayId, string name, DateTime date, string? description, bool confirmed);

    /// <summary>Task 25: turns a coming holiday off, so its slots can be booked again.</summary>
    Task<BranchTimeResult> RemoveAsync(int branchHolidayId);
}
