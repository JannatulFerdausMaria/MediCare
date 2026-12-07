using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IScheduleSlotRepository
{
    Task<ScheduleSlot?> GetByIdAsync(long scheduleSlotId);
    Task<IEnumerable<ScheduleSlot>> GetAllAsync();
    Task AddAsync(ScheduleSlot entity);
    Task UpdateAsync(ScheduleSlot entity);
    Task DeleteAsync(long scheduleSlotId);

    // Saved slots of one doctor assignment between two dates (tracked, so they can be updated).
    Task<List<ScheduleSlot>> GetByAssignmentInRangeAsync(int doctorBranchDepartmentId, DateTime fromDate, DateTime toDate);

    // Insert new slots and save changes to existing ones in one SaveChanges call.
    Task SaveSlotsAsync(IEnumerable<ScheduleSlot> newSlots);

    // Slot with Doctor, Branch and Department names (read-only).
    Task<ScheduleSlot?> GetWithDetailsAsync(long scheduleSlotId);
}
