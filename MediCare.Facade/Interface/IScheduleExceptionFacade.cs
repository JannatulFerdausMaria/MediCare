namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IScheduleExceptionFacade
{
    Task<ScheduleException?> GetByIdAsync(int scheduleExceptionId);
    Task<IEnumerable<ScheduleException>> GetAllAsync();
    Task AddAsync(ScheduleException entity);
    Task UpdateAsync(ScheduleException entity);
    Task DeleteAsync(int scheduleExceptionId);
}
