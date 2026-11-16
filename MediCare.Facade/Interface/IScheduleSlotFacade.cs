namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IScheduleSlotFacade
{
    Task<ScheduleSlot?> GetByIdAsync(long scheduleSlotId);
    Task<IEnumerable<ScheduleSlot>> GetAllAsync();
    Task AddAsync(ScheduleSlot entity);
    Task UpdateAsync(ScheduleSlot entity);
    Task DeleteAsync(long scheduleSlotId);
}
