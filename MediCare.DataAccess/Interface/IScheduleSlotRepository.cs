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
}
