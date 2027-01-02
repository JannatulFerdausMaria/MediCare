using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class DoctorScheduleFacade : IDoctorScheduleFacade
{
    private readonly IDoctorScheduleRepository _repository;
    private readonly IDoctorBranchDepartmentRepository _assignmentRepository;
    private readonly IBranchDepartmentRepository _branchDepartmentRepository;
    private readonly IScheduleExceptionRepository _exceptionRepository;
    private readonly IBranchHolidayRepository _holidayRepository;
    private readonly IBranchWorkingHourRepository _workingHourRepository;

    public DoctorScheduleFacade(
        IDoctorScheduleRepository repository,
        IDoctorBranchDepartmentRepository assignmentRepository,
        IBranchDepartmentRepository branchDepartmentRepository,
        IScheduleExceptionRepository exceptionRepository,
        IBranchHolidayRepository holidayRepository,
        IBranchWorkingHourRepository workingHourRepository)
    {
        _repository = repository;
        _assignmentRepository = assignmentRepository;
        _branchDepartmentRepository = branchDepartmentRepository;
        _exceptionRepository = exceptionRepository;
        _holidayRepository = holidayRepository;
        _workingHourRepository = workingHourRepository;
    }

    public Task<DoctorSchedule?> GetByIdAsync(int doctorScheduleId)
    {
        return _repository.GetByIdAsync(doctorScheduleId);
    }

    public Task<IEnumerable<DoctorSchedule>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(DoctorSchedule entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(DoctorSchedule entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int doctorScheduleId)
    {
        return _repository.DeleteAsync(doctorScheduleId);
    }

    public async Task<List<string>> ValidateAsync(DoctorSchedule schedule)
    {
        var errors = new List<string>();

        // 1. Basic time rules.
        if (schedule.EndTime <= schedule.StartTime)
        {
            errors.Add("End time must be later than start time.");
        }
        else if ((schedule.EndTime - schedule.StartTime).TotalMinutes < schedule.SlotDurationMinutes)
        {
            errors.Add("The time range is shorter than one slot.");
        }

        if (schedule.EffectiveTo.HasValue && schedule.EffectiveTo.Value.Date < schedule.EffectiveFrom.Date)
        {
            errors.Add("Effective To cannot be earlier than Effective From.");
        }

        // 2. The doctor assignment must exist and be active.
        var assignment = await _assignmentRepository.GetByIdAsync(schedule.DoctorBranchDepartmentId);

        if (assignment is null || !assignment.IsActive)
        {
            errors.Add("Please select an active doctor assignment.");
            return errors;
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        // 3. BR-02: a doctor cannot have two overlapping schedules,
        //    even in different branches or departments.
        var doctorSchedules = await _repository.GetActiveByDoctorAsync(assignment.DoctorId);

        var clash = doctorSchedules.FirstOrDefault(other =>
            other.DoctorScheduleId != schedule.DoctorScheduleId &&
            other.DayOfWeek == schedule.DayOfWeek &&
            schedule.StartTime < other.EndTime &&
            other.StartTime < schedule.EndTime &&
            DateRangesOverlap(schedule.EffectiveFrom, schedule.EffectiveTo,
                              other.EffectiveFrom, other.EffectiveTo));

        if (clash is not null)
        {
            var place = $"{clash.DoctorBranchDepartment?.BranchDepartment?.Branch?.BranchName} - " +
                        $"{clash.DoctorBranchDepartment?.BranchDepartment?.Department?.DepartmentName}";

            errors.Add(
                $"Schedule overlaps with an existing schedule on {(DayOfWeek)clash.DayOfWeek} " +
                $"{FormatTime(clash.StartTime)} - {FormatTime(clash.EndTime)} ({place}).");
        }

        // 4. If branch working hours are set for this day, the schedule must fit inside them.
        var branchDepartment = await _branchDepartmentRepository.GetByIdAsync(assignment.BranchDepartmentId);

        if (branchDepartment is not null)
        {
            var workingHour = (await _workingHourRepository.GetAllAsync())
                .FirstOrDefault(x => x.BranchId == branchDepartment.BranchId &&
                                     x.DayOfWeek == schedule.DayOfWeek);

            if (workingHour is not null)
            {
                if (workingHour.IsClosed)
                {
                    errors.Add($"The branch is closed on {(DayOfWeek)schedule.DayOfWeek}.");
                }
                else if (schedule.StartTime < workingHour.OpeningTime ||
                         schedule.EndTime > workingHour.ClosingTime)
                {
                    errors.Add(
                        $"Schedule must be within branch hours " +
                        $"{FormatTime(workingHour.OpeningTime)} - {FormatTime(workingHour.ClosingTime)}.");
                }
            }
        }

        return errors;
    }

    public async Task<List<SlotPreviewItem>> GetSlotPreviewAsync(
        int doctorBranchDepartmentId, DateTime fromDate, int days)
    {
        var result = new List<SlotPreviewItem>();

        days = Math.Clamp(days, 1, ScheduleRules.MaxPreviewDays);
        var from = fromDate.Date;
        var to = from.AddDays(days - 1);

        var schedules = (await _repository.GetActiveByAssignmentAsync(doctorBranchDepartmentId)).ToList();

        if (schedules.Count == 0)
        {
            return result;
        }

        var branchId = schedules[0].DoctorBranchDepartment?.BranchDepartment?.BranchId;

        // Only APPROVED leave blocks slots. Pending leave does not.
        var approvedLeaves = (await _exceptionRepository
                .GetByAssignmentInRangeAsync(doctorBranchDepartmentId, from, to))
            .Where(x => x.Status == ScheduleExceptionStatus.Approved)
            .ToList();

        var holidays = (await _holidayRepository.GetAllAsync())
            .Where(x => x.IsActive && x.BranchId == branchId &&
                        x.HolidayDate.Date >= from && x.HolidayDate.Date <= to)
            .ToList();

        // Task 25: a schedule can be older than the branch hours, so the hours are checked here too.
        var branchHours = branchId.HasValue
            ? await _workingHourRepository.GetByBranchAsync(branchId.Value)
            : new List<BranchWorkingHour>();

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var dayOfWeek = (byte)date.DayOfWeek;

            var todaysSchedules = schedules
                .Where(s => s.DayOfWeek == dayOfWeek &&
                            s.EffectiveFrom.Date <= date &&
                            (!s.EffectiveTo.HasValue || s.EffectiveTo.Value.Date >= date))
                .OrderBy(s => s.StartTime);

            var holiday = holidays.FirstOrDefault(h => h.HolidayDate.Date == date);

            foreach (var schedule in todaysSchedules)
            {
                var duration = TimeSpan.FromMinutes(schedule.SlotDurationMinutes);

                for (var start = schedule.StartTime; start + duration <= schedule.EndTime; start += duration)
                {
                    var end = start + duration;
                    var slot = new SlotPreviewItem
                    {
                        Date = date,
                        StartTime = start,
                        EndTime = end,
                        Capacity = schedule.Capacity
                    };

                    if (holiday is not null)
                    {
                        slot.IsBlocked = true;
                        slot.BlockReason = $"Branch holiday: {holiday.HolidayName}";
                    }
                    else if (BranchWorkingHourFacade.BlockReason(branchHours, date, start, end) is { } closedReason)
                    {
                        slot.IsBlocked = true;
                        slot.BlockReason = closedReason;
                    }
                    else
                    {
                        var leave = approvedLeaves.FirstOrDefault(l => LeaveCoversSlot(l, date, start, end));

                        if (leave is not null)
                        {
                            slot.IsBlocked = true;
                            slot.BlockReason = $"Doctor leave: {leave.Reason}";
                        }
                    }

                    result.Add(slot);
                }
            }
        }

        return result;
    }

    // Also used to find booked appointments before a leave is approved (Task 27).
    public static bool LeaveCoversSlot(ScheduleException leave, DateTime date, TimeSpan start, TimeSpan end)
    {
        if (date < leave.StartDate.Date || date > leave.EndDate.Date)
        {
            return false;
        }

        // Full day leave, or no time given: the whole day is blocked.
        if (leave.ExceptionType == ScheduleExceptionTypes.FullDay ||
            !leave.StartTime.HasValue || !leave.EndTime.HasValue)
        {
            return true;
        }

        // Partial day: blocked only if the slot overlaps the leave time range.
        return start < leave.EndTime.Value && leave.StartTime.Value < end;
    }

    private static bool DateRangesOverlap(DateTime aFrom, DateTime? aTo, DateTime bFrom, DateTime? bTo)
    {
        var aEnd = aTo?.Date ?? DateTime.MaxValue.Date;
        var bEnd = bTo?.Date ?? DateTime.MaxValue.Date;
        return aFrom.Date <= bEnd && bFrom.Date <= aEnd;
    }

    private static string FormatTime(TimeSpan time)
    {
        return DateTime.Today.Add(time).ToString("hh:mm tt");
    }
}
