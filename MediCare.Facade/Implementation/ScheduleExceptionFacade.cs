using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class ScheduleExceptionFacade : IScheduleExceptionFacade
{
    private readonly IScheduleExceptionRepository _repository;
    private readonly IAppointmentRepository _appointments;

    public ScheduleExceptionFacade(IScheduleExceptionRepository repository, IAppointmentRepository appointments)
    {
        _repository = repository;
        _appointments = appointments;
    }

    public Task<ScheduleException?> GetByIdAsync(int scheduleExceptionId)
    {
        return _repository.GetByIdAsync(scheduleExceptionId);
    }

    public Task<IEnumerable<ScheduleException>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(ScheduleException entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(ScheduleException entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public async Task<List<Appointment>> GetBookedAppointmentsAsync(ScheduleException leave)
    {
        var now = DateTime.Now;
        var result = new List<Appointment>();

        for (var day = leave.StartDate.Date; day <= leave.EndDate.Date; day = day.AddDays(1))
        {
            if (day < now.Date) continue;

            result.AddRange((await _appointments.SearchAsync(null, day, null, leave.DoctorBranchDepartmentId))
                .Where(a => a.Status == AppointmentStatus.Confirmed ||
                            (a.Status == AppointmentStatus.Pending && (a.ExpiresAt is null || a.ExpiresAt > now)))
                .Where(a => day.Add(a.ScheduleSlot.StartTime) > now)
                .Where(a => DoctorScheduleFacade.LeaveCoversSlot(leave, day, a.ScheduleSlot.StartTime, a.ScheduleSlot.EndTime)));
        }

        return result;
    }

    public Task DeleteAsync(int scheduleExceptionId)
    {
        return _repository.DeleteAsync(scheduleExceptionId);
    }
}
