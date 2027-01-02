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

    /// <summary>
    /// Task 27 (BR-02): booked appointments that fall in this leave, earliest first.
    /// A leave is approved only when this list is empty.
    /// </summary>
    Task<List<Appointment>> GetBookedAppointmentsAsync(ScheduleException leave);
}
