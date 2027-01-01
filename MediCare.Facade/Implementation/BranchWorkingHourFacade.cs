using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class BranchWorkingHourFacade : IBranchWorkingHourFacade
{
    private readonly IBranchWorkingHourRepository _repository;
    private readonly IBranchHolidayRepository _holidayRepository;

    public BranchWorkingHourFacade(
        IBranchWorkingHourRepository repository,
        IBranchHolidayRepository holidayRepository)
    {
        _repository = repository;
        _holidayRepository = holidayRepository;
    }

    public Task<BranchWorkingHour?> GetByIdAsync(int branchWorkingHourId)
    {
        return _repository.GetByIdAsync(branchWorkingHourId);
    }

    public Task<IEnumerable<BranchWorkingHour>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(BranchWorkingHour entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(BranchWorkingHour entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int branchWorkingHourId)
    {
        return _repository.DeleteAsync(branchWorkingHourId);
    }

    // ---------------- Task 25: weekly hours of a branch ----------------

    public async Task<List<BranchDayHours>> GetWeekAsync(int branchId)
    {
        var saved = await _repository.GetByBranchAsync(branchId);

        return BranchTimeRules.WeekDays.Select(day =>
        {
            var row = saved.FirstOrDefault(x => x.DayOfWeek == day);

            return new BranchDayHours
            {
                DayOfWeek = day,
                Status = row is null ? BranchDayStatus.NotSet : row.IsClosed ? BranchDayStatus.Closed : BranchDayStatus.Open,
                OpeningTime = row is null || row.IsClosed ? null : row.OpeningTime,
                ClosingTime = row is null || row.IsClosed ? null : row.ClosingTime
            };
        }).ToList();
    }

    public async Task<BranchTimeResult> SaveWeekAsync(int branchId, List<BranchDayHours> week, bool confirmed)
    {
        // 1. Every day must be there once, and an open day needs a correct time range.
        if (week.Count != 7 || week.Select(d => d.DayOfWeek).Distinct().Count() != 7 || week.Any(d => d.DayOfWeek > 6))
        {
            return BranchTimeResult.Fail("The week is not complete. Please reload the page and try again.");
        }

        var errors = new List<string>();

        foreach (var day in week)
        {
            if (!BranchDayStatus.All.Contains(day.Status))
            {
                errors.Add($"{day.DayName}: choose Open, Closed or Not set.");
            }
            else if (day.Status == BranchDayStatus.Open)
            {
                if (!day.OpeningTime.HasValue || !day.ClosingTime.HasValue)
                {
                    errors.Add($"{day.DayName}: opening and closing time are required for an open day.");
                }
                else if (day.ClosingTime <= day.OpeningTime)
                {
                    errors.Add($"{day.DayName}: closing time must be later than opening time (for midnight use 11:59 PM).");
                }
            }
        }

        if (errors.Count > 0)
        {
            return BranchTimeResult.Fail(errors.ToArray());
        }

        var rows = week.Where(d => d.Status != BranchDayStatus.NotSet).Select(d => new BranchWorkingHour
        {
            BranchId = branchId,
            DayOfWeek = d.DayOfWeek,
            IsClosed = d.Status == BranchDayStatus.Closed,
            // The columns cannot be empty. A closed day keeps a default time that nobody uses.
            OpeningTime = d.Status == BranchDayStatus.Open ? d.OpeningTime!.Value : BranchTimeRules.DefaultOpening,
            ClosingTime = d.Status == BranchDayStatus.Open ? d.ClosingTime!.Value : BranchTimeRules.DefaultClosing
        }).ToList();

        // 2. Appointments that are already booked outside the new hours: staff must say "save anyway".
        var affected = (await _holidayRepository.GetOpenAppointmentsAsync(new[] { branchId }, DateTime.Today, null))
            .Where(a => BlockReason(rows, a.ScheduleSlot.SlotDate, a.ScheduleSlot.StartTime, a.ScheduleSlot.EndTime) is not null)
            .ToList();

        if (affected.Count > 0 && !confirmed)
        {
            return BranchTimeResult.NeedConfirm(affected);
        }

        try
        {
            await _repository.SaveWeekAsync(branchId, rows);
        }
        catch (DbUpdateException)
        {
            return BranchTimeResult.Fail("Someone else saved this branch's hours at the same moment. Please reload and try again.");
        }

        return BranchTimeResult.Ok("Working hours saved.", affected);
    }

    public async Task<List<DoctorSchedule>> GetSchedulesOutsideHoursAsync(int branchId)
    {
        var hours = await _repository.GetByBranchAsync(branchId);
        var schedules = await _repository.GetBranchSchedulesAsync(branchId);

        return schedules
            .Where(s =>
            {
                var day = hours.FirstOrDefault(h => h.DayOfWeek == s.DayOfWeek);
                return day is not null &&
                       BranchTimeRules.BlockReason(day.IsClosed, day.OpeningTime, day.ClosingTime, s.StartTime, s.EndTime) is not null;
            })
            .OrderBy(s => BranchTimeRules.WeekOrder(s.DayOfWeek)).ThenBy(s => s.StartTime)
            .ToList();
    }

    // Why a time is outside the branch hours (null = inside, or that day is not set).
    internal static string? BlockReason(IEnumerable<BranchWorkingHour> hours, DateTime date, TimeSpan start, TimeSpan end)
    {
        var day = hours.FirstOrDefault(h => h.DayOfWeek == (byte)date.DayOfWeek);

        return day is null
            ? null
            : BranchTimeRules.BlockReason(day.IsClosed, day.OpeningTime, day.ClosingTime, start, end);
    }
}
