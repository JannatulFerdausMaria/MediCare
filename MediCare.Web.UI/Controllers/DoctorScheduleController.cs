using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Doctor weekly schedule: list, create, edit, deactivate and slot preview.
/// URL: /admin/doctor-schedules
/// Task 22 (FR-03): a Branch Manager sees and changes only the schedules of their branches.
/// </summary>
[Authorize(Roles = AppRoles.SystemAdministrator + "," + AppRoles.BranchManager)]
[BranchGuard(BranchRecord.DoctorSchedule)]
[BranchGuard(BranchRecord.Assignment, "assignmentId")]
[Route(UrlRewrite.AdminUrl.DoctorSchedules)]
public class DoctorScheduleController : Controller
{
    private readonly IDoctorScheduleFacade _scheduleFacade;
    private readonly IDoctorBranchDepartmentFacade _assignmentFacade;

    public DoctorScheduleController(
        IDoctorScheduleFacade scheduleFacade,
        IDoctorBranchDepartmentFacade assignmentFacade)
    {
        _scheduleFacade = scheduleFacade;
        _assignmentFacade = assignmentFacade;
    }

    // GET /admin/doctor-schedules?assignmentId=5
    [HttpGet("")]
    public async Task<IActionResult> Index(int? assignmentId)
    {
        var schedules = (await _scheduleFacade.GetAllAsync())
            .Where(x => x.IsActive)
            .Where(x => !assignmentId.HasValue || x.DoctorBranchDepartmentId == assignmentId.Value)
            .OrderBy(x => x.DoctorBranchDepartment?.Doctor?.FullName)
            .ThenBy(x => WeekOrder(x.DayOfWeek))
            .ThenBy(x => x.StartTime)
            .ToList();

        schedules = await HttpContext.FilterByBranchAsync(BranchRecord.Assignment, schedules, x => x.DoctorBranchDepartmentId);

        await LoadAssignmentsAsync(assignmentId);
        ViewBag.SelectedAssignmentId = assignmentId;

        return View(schedules);
    }

    // GET /admin/doctor-schedules/create
    [HttpGet("create")]
    public async Task<IActionResult> Create(int? assignmentId)
    {
        await LoadDropdownsAsync(assignmentId, 0);
        return View(new DoctorScheduleViewModel { DoctorBranchDepartmentId = assignmentId });
    }

    // POST /admin/doctor-schedules/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DoctorScheduleViewModel model)
    {
        var entity = new DoctorSchedule { IsActive = true, CreatedAt = DateTime.Now };
        CopyToEntity(model, entity);
        await CheckAssignmentBranchAsync(model.DoctorBranchDepartmentId);

        if (ModelState.IsValid)
        {
            foreach (var error in await _scheduleFacade.ValidateAsync(entity))
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model.DoctorBranchDepartmentId, model.DayOfWeek);
            return View(model);
        }

        await _scheduleFacade.AddAsync(entity);

        TempData["SuccessMessage"] = "Schedule created successfully.";
        return RedirectToAction(nameof(Index), new { assignmentId = entity.DoctorBranchDepartmentId });
    }

    // GET /admin/doctor-schedules/edit/3
    [HttpGet("edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var entity = await _scheduleFacade.GetByIdAsync(id);

        if (entity is null || !entity.IsActive)
        {
            return NotFound();
        }

        var model = new DoctorScheduleViewModel
        {
            DoctorScheduleId = entity.DoctorScheduleId,
            DoctorBranchDepartmentId = entity.DoctorBranchDepartmentId,
            DayOfWeek = entity.DayOfWeek,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            SlotDurationMinutes = entity.SlotDurationMinutes,
            Capacity = entity.Capacity,
            EffectiveFrom = entity.EffectiveFrom,
            EffectiveTo = entity.EffectiveTo
        };

        await LoadDropdownsAsync(model.DoctorBranchDepartmentId, model.DayOfWeek);
        return View(model);
    }

    // POST /admin/doctor-schedules/edit/3
    [HttpPost("edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DoctorScheduleViewModel model)
    {
        if (id != model.DoctorScheduleId)
        {
            return BadRequest();
        }

        var entity = await _scheduleFacade.GetByIdAsync(id);

        if (entity is null || !entity.IsActive)
        {
            return NotFound();
        }

        CopyToEntity(model, entity);
        await CheckAssignmentBranchAsync(model.DoctorBranchDepartmentId);

        if (ModelState.IsValid)
        {
            foreach (var error in await _scheduleFacade.ValidateAsync(entity))
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model.DoctorBranchDepartmentId, model.DayOfWeek);
            return View(model);
        }

        await _scheduleFacade.UpdateAsync(entity);

        TempData["SuccessMessage"] = "Schedule updated successfully.";
        return RedirectToAction(nameof(Index), new { assignmentId = entity.DoctorBranchDepartmentId });
    }

    // POST /admin/doctor-schedules/deactivate/3  (soft delete)
    [HttpPost("deactivate/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        var entity = await _scheduleFacade.GetByIdAsync(id);

        if (entity is null)
        {
            return NotFound();
        }

        entity.IsActive = false;
        await _scheduleFacade.UpdateAsync(entity);

        TempData["SuccessMessage"] = "Schedule deactivated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET /admin/doctor-schedules/preview?assignmentId=5&fromDate=2026-12-05&days=7
    [HttpGet("preview")]
    public async Task<IActionResult> Preview(int? assignmentId, DateTime? fromDate, int days = 7)
    {
        var model = new SlotPreviewViewModel
        {
            DoctorBranchDepartmentId = assignmentId,
            FromDate = (fromDate ?? DateTime.Today).Date,
            Days = Math.Clamp(days, 1, ScheduleRules.MaxPreviewDays)
        };

        var assignments = await LoadAssignmentsAsync(assignmentId);

        if (assignmentId.HasValue)
        {
            model.AssignmentName = assignments
                .FirstOrDefault(x => x.Value == assignmentId.Value.ToString())?.Text;

            model.Slots = await _scheduleFacade.GetSlotPreviewAsync(
                assignmentId.Value, model.FromDate, model.Days);
        }

        return View(model);
    }

    private static void CopyToEntity(DoctorScheduleViewModel model, DoctorSchedule entity)
    {
        entity.DoctorBranchDepartmentId = model.DoctorBranchDepartmentId ?? 0;
        entity.DayOfWeek = model.DayOfWeek;
        entity.StartTime = model.StartTime;
        entity.EndTime = model.EndTime;
        entity.SlotDurationMinutes = model.SlotDurationMinutes;
        entity.Capacity = model.Capacity;
        entity.EffectiveFrom = model.EffectiveFrom.Date;
        entity.EffectiveTo = model.EffectiveTo?.Date;
    }

    // Task 22: the chosen doctor assignment must be in the user's branches.
    private async Task CheckAssignmentBranchAsync(int? assignmentId)
    {
        if (assignmentId.HasValue && !await HttpContext.CanAccessAsync(BranchRecord.Assignment, assignmentId.Value))
        {
            ModelState.AddModelError(nameof(DoctorScheduleViewModel.DoctorBranchDepartmentId),
                "You can only manage doctors of your own branch.");
        }
    }

    // Week starts on Saturday (Bangladesh): Sat, Sun, Mon ... Fri.
    private static int WeekOrder(byte dayOfWeek) => (dayOfWeek + 1) % 7;

    private async Task LoadDropdownsAsync(int? selectedAssignmentId, byte selectedDay)
    {
        await LoadAssignmentsAsync(selectedAssignmentId);

        ViewBag.Days = Enumerable.Range(0, 7)
            .OrderBy(d => WeekOrder((byte)d))
            .Select(d => new SelectListItem
            {
                Value = d.ToString(),
                Text = ((DayOfWeek)d).ToString(),
                Selected = d == selectedDay
            })
            .ToList();
    }

    // Active doctor assignments as "Doctor - Branch - Department".
    private async Task<List<SelectListItem>> LoadAssignmentsAsync(int? selectedId)
    {
        var scope = await HttpContext.BranchScopeAsync();

        var assignments = (await _assignmentFacade.GetAllAsync())
            .Where(x => x.IsActive && (x.Doctor?.IsActive ?? false))
            .Where(x => scope.CanSee(x.BranchDepartment?.BranchId))
            .OrderBy(x => x.Doctor?.FullName)
            .Select(x => new SelectListItem
            {
                Value = x.DoctorBranchDepartmentId.ToString(),
                Text = $"{x.Doctor?.FullName} - {x.BranchDepartment?.Branch?.BranchName} - " +
                       $"{x.BranchDepartment?.Department?.DepartmentName}",
                Selected = x.DoctorBranchDepartmentId == selectedId
            })
            .ToList();

        ViewBag.Assignments = assignments;
        return assignments;
    }
}
