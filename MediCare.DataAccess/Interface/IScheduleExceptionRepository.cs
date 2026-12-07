using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IScheduleExceptionRepository
{
    Task<ScheduleException?> GetByIdAsync(int scheduleExceptionId);
    Task<IEnumerable<ScheduleException>> GetAllAsync();
    Task AddAsync(ScheduleException entity);
    Task UpdateAsync(ScheduleException entity);
    Task DeleteAsync(int scheduleExceptionId);

    // All exceptions of one assignment that touch the date range [fromDate, toDate].
    Task<IEnumerable<ScheduleException>> GetByAssignmentInRangeAsync(
        int doctorBranchDepartmentId, DateTime fromDate, DateTime toDate);
}
