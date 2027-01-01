using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class BranchHolidayFacade : IBranchHolidayFacade
{
    private readonly IBranchHolidayRepository _repository;

    public BranchHolidayFacade(IBranchHolidayRepository repository)
    {
        _repository = repository;
    }

    public Task<BranchHoliday?> GetByIdAsync(int branchHolidayId)
    {
        return _repository.GetByIdAsync(branchHolidayId);
    }

    public Task<IEnumerable<BranchHoliday>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(BranchHoliday entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(BranchHoliday entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int branchHolidayId)
    {
        return _repository.DeleteAsync(branchHolidayId);
    }

    // ---------------- Task 25: holiday screen ----------------

    public async Task<List<BranchHolidayRow>> GetListAsync(IReadOnlyCollection<int>? branchIds, bool past)
    {
        var today = DateTime.Today;

        if (past)
        {
            return (await _repository.GetActiveAsync(branchIds, today.AddYears(-1), today.AddDays(-1)))
                .OrderByDescending(h => h.HolidayDate).ThenBy(h => h.Branch.BranchName)
                .Select(h => new BranchHolidayRow { Holiday = h })
                .ToList();
        }

        var holidays = await _repository.GetActiveAsync(branchIds, today, DateTime.MaxValue);

        if (holidays.Count == 0)
        {
            return new List<BranchHolidayRow>();
        }

        var appointments = await _repository.GetOpenAppointmentsAsync(
            holidays.Select(h => h.BranchId).Distinct().ToList(), today, holidays.Max(h => h.HolidayDate));

        return holidays
            .OrderBy(h => h.HolidayDate).ThenBy(h => h.Branch.BranchName)
            .Select(h => new BranchHolidayRow
            {
                Holiday = h,
                BookedAppointments = appointments.Count(a => IsOn(a, h.BranchId, h.HolidayDate))
            })
            .ToList();
    }

    public async Task<BranchTimeResult> AddRangeAsync(BranchHolidayInput input, bool confirmed)
    {
        var name = (input.HolidayName ?? string.Empty).Trim();
        var from = input.FromDate.Date;
        var to = input.ToDate.Date;
        var branchIds = input.BranchIds.Distinct().ToList();

        var errors = CheckText(name, input.Description);

        if (branchIds.Count == 0) errors.Add("Please choose at least one branch.");
        if (from < DateTime.Today) errors.Add("The holiday cannot be in the past.");

        if (to < from)
        {
            errors.Add("To date cannot be earlier than From date.");
        }
        else if ((to - from).TotalDays >= BranchTimeRules.MaxHolidayDays)
        {
            errors.Add($"You can add at most {BranchTimeRules.MaxHolidayDays} days at once.");
        }

        if (errors.Count > 0)
        {
            return BranchTimeResult.Fail(errors.ToArray());
        }

        // A branch can have one row per date. A row that was turned off before is turned on again.
        var saved = await _repository.GetForSaveAsync(branchIds, from, to);
        var days = Enumerable.Range(0, (int)(to - from).TotalDays + 1).Select(i => from.AddDays(i)).ToList();

        var wanted = branchIds.SelectMany(b => days.Select(d => (BranchId: b, Date: d))).ToList();
        var toAdd = wanted
            .Where(w => !saved.Any(s => s.IsActive && s.BranchId == w.BranchId && s.HolidayDate.Date == w.Date))
            .ToList();

        if (toAdd.Count == 0)
        {
            return BranchTimeResult.Fail(wanted.Count == 1
                ? "This branch already has a holiday on that date."
                : "All of these dates are already holidays.");
        }

        var affected = (await _repository.GetOpenAppointmentsAsync(branchIds, from, to))
            .Where(a => toAdd.Any(w => IsOn(a, w.BranchId, w.Date)))
            .ToList();

        if (affected.Count > 0 && !confirmed)
        {
            return BranchTimeResult.NeedConfirm(affected);
        }

        var newRows = new List<BranchHoliday>();

        foreach (var (branchId, date) in toAdd)
        {
            var row = saved.FirstOrDefault(s => s.BranchId == branchId && s.HolidayDate.Date == date);

            if (row is null)
            {
                row = new BranchHoliday { BranchId = branchId, HolidayDate = date, CreatedAt = DateTime.Now };
                newRows.Add(row);
            }

            row.HolidayName = name;
            row.Description = Clean(input.Description);
            row.IsActive = true;
        }

        var error = await SaveAsync(newRows);

        if (error is not null)
        {
            return BranchTimeResult.Fail(error);
        }

        var skipped = wanted.Count - toAdd.Count;

        return BranchTimeResult.Ok(
            $"Holiday saved: {toAdd.Count} day(s)." +
            (skipped > 0 ? $" {skipped} day(s) were already a holiday and were not changed." : ""), affected);
    }

    public async Task<BranchTimeResult> EditAsync(
        int branchHolidayId, string name, DateTime date, string? description, bool confirmed)
    {
        name = (name ?? string.Empty).Trim();
        date = date.Date;

        var row = await _repository.GetByIdAsync(branchHolidayId);

        if (row is null || !row.IsActive)
        {
            return BranchTimeResult.Fail("Holiday not found.");
        }

        if (row.HolidayDate.Date < DateTime.Today)
        {
            return BranchTimeResult.Fail("A past holiday cannot be changed.");
        }

        var errors = CheckText(name, description);
        if (date < DateTime.Today) errors.Add("The holiday cannot be in the past.");

        if (errors.Count > 0)
        {
            return BranchTimeResult.Fail(errors.ToArray());
        }

        var affected = new List<Appointment>();

        // The row that is saved as the holiday. Normally the same row, with the new date.
        var target = row;

        if (date != row.HolidayDate.Date)
        {
            var other = (await _repository.GetForSaveAsync(new[] { row.BranchId }, date, date)).FirstOrDefault();

            if (other is { IsActive: true })
            {
                return BranchTimeResult.Fail("This branch already has a holiday on that date.");
            }

            affected = await _repository.GetOpenAppointmentsAsync(new[] { row.BranchId }, date, date);

            if (affected.Count > 0 && !confirmed)
            {
                return BranchTimeResult.NeedConfirm(affected);
            }

            if (other is not null)
            {
                // That date has a row that was turned off before (one row per date): use it, turn this one off.
                row.IsActive = false;
                target = other;
            }
        }

        target.HolidayName = name;
        target.HolidayDate = date;
        target.Description = Clean(description);
        target.IsActive = true;

        var error = await SaveAsync(Array.Empty<BranchHoliday>());
        return error is null ? BranchTimeResult.Ok("Holiday updated.", affected) : BranchTimeResult.Fail(error);
    }

    public async Task<BranchTimeResult> RemoveAsync(int branchHolidayId)
    {
        var row = await _repository.GetByIdAsync(branchHolidayId);

        if (row is null || !row.IsActive)
        {
            return BranchTimeResult.Fail("Holiday not found.");
        }

        if (row.HolidayDate.Date < DateTime.Today)
        {
            return BranchTimeResult.Fail("A past holiday cannot be removed.");
        }

        row.IsActive = false;

        var error = await SaveAsync(Array.Empty<BranchHoliday>());
        return error is null
            ? BranchTimeResult.Ok("Holiday removed. The slots of that day can be booked again.")
            : BranchTimeResult.Fail(error);
    }

    private async Task<string?> SaveAsync(IEnumerable<BranchHoliday> newRows)
    {
        try
        {
            await _repository.SaveAsync(newRows);
            return null;
        }
        catch (DbUpdateException)
        {
            // Two people added the same date at the same moment (unique index Branch + Date).
            return "Someone else changed the holidays at the same moment. Please reload and try again.";
        }
    }

    private static List<string> CheckText(string name, string? description)
    {
        var errors = new List<string>();
        if (name.Length == 0) errors.Add("Holiday name is required.");
        if (name.Length > 150) errors.Add("Holiday name can be at most 150 letters.");
        if ((description ?? string.Empty).Trim().Length > 250) errors.Add("Note can be at most 250 letters.");
        return errors;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static bool IsOn(Appointment a, int branchId, DateTime date) =>
        a.ScheduleSlot.SlotDate.Date == date.Date &&
        a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment?.BranchId == branchId;
}
