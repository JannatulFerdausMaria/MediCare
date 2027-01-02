using System.Security.Claims;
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
/// Doctor leave / unavailability (ScheduleException) with approval flow.
/// URL: /admin/schedule-exceptions
/// Task 22 (FR-03): a Branch Manager sees, creates and approves leave only for doctors of their branches.
/// </summary>
[Authorize(Roles = AppRoles.SystemAdministrator + "," + AppRoles.BranchManager)]
[BranchGuard(BranchRecord.ScheduleException)]
[Route(UrlRewrite.AdminUrl.ScheduleExceptions)]
public class ScheduleExceptionController : Controller
{
    private readonly IScheduleExceptionFacade _exceptionFacade;
    private readonly IDoctorBranchDepartmentFacade _assignmentFacade;

    public ScheduleExceptionController(
        IScheduleExceptionFacade exceptionFacade,
        IDoctorBranchDepartmentFacade assignmentFacade)
    {
        _exceptionFacade = exceptionFacade;
        _assignmentFacade = assignmentFacade;
    }

    // GET /admin/schedule-exceptions?status=Pending
    [HttpGet("")]
    public async Task<IActionResult> Index(string? status)
    {
        var items = (await _exceptionFacade.GetAllAsync())
            .Where(x => string.IsNullOrEmpty(status) || x.Status == status)
            .OrderBy(x => x.Status == ScheduleExceptionStatus.Pending ? 0 : 1)
            .ThenByDescending(x => x.StartDate)
            .ToList();

        items = await HttpContext.FilterByBranchAsync(BranchRecord.Assignment, items, x => x.DoctorBranchDepartmentId);

        // Task 27: booked appointments inside a pending leave (they must be moved or cancelled before approval).
        var booked = new Dictionary<int, List<Appointment>>();

        foreach (var leave in items.Where(x => x.Status == ScheduleExceptionStatus.Pending))
        {
            booked[leave.ScheduleExceptionId] = await _exceptionFacade.GetBookedAppointmentsAsync(leave);
        }

        ViewBag.Booked = booked;
        ViewBag.Status = status;
        return View(items);
    }

    // GET /admin/schedule-exceptions/create
    [HttpGet("create")]
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync(null, ScheduleExceptionTypes.FullDay);
        return View(new ScheduleExceptionCreateViewModel());
    }

    // POST /admin/schedule-exceptions/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ScheduleExceptionCreateViewModel model)
    {
        if (!ScheduleExceptionTypes.All.Contains(model.ExceptionType))
        {
            ModelState.AddModelError(nameof(model.ExceptionType), "Invalid leave type.");
        }

        if (model.StartDate.Date < DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.StartDate), "Start date cannot be in the past.");
        }

        if (model.EndDate.Date < model.StartDate.Date)
        {
            ModelState.AddModelError(nameof(model.EndDate), "End date cannot be earlier than start date.");
        }

        if (model.ExceptionType == ScheduleExceptionTypes.PartialDay)
        {
            if (!model.StartTime.HasValue || !model.EndTime.HasValue)
            {
                ModelState.AddModelError(nameof(model.StartTime), "From and To time are required for partial day leave.");
            }
            else if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError(nameof(model.EndTime), "To time must be later than From time.");
            }
        }
        else
        {
            // Full day leave never keeps a time range.
            model.StartTime = null;
            model.EndTime = null;
        }

        var assignment = model.DoctorBranchDepartmentId.HasValue
            ? await _assignmentFacade.GetByIdAsync(model.DoctorBranchDepartmentId.Value)
            : null;

        if (assignment is null || !assignment.IsActive)
        {
            ModelState.AddModelError(nameof(model.DoctorBranchDepartmentId), "Please select an active doctor assignment.");
        }
        else if (!await HttpContext.CanAccessAsync(BranchRecord.Assignment, assignment.DoctorBranchDepartmentId))
        {
            ModelState.AddModelError(nameof(model.DoctorBranchDepartmentId), "You can only add leave for doctors of your own branch.");
        }

        // A doctor cannot have two Pending/Approved leaves on the same dates.
        if (ModelState.IsValid)
        {
            var overlapping = (await _exceptionFacade.GetAllAsync()).Any(x =>
                x.DoctorBranchDepartmentId == model.DoctorBranchDepartmentId &&
                (x.Status == ScheduleExceptionStatus.Pending || x.Status == ScheduleExceptionStatus.Approved) &&
                x.StartDate.Date <= model.EndDate.Date &&
                x.EndDate.Date >= model.StartDate.Date);

            if (overlapping)
            {
                ModelState.AddModelError(string.Empty,
                    "This doctor already has a pending or approved leave on these dates.");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model.DoctorBranchDepartmentId, model.ExceptionType);
            return View(model);
        }

        var entity = new ScheduleException
        {
            DoctorBranchDepartmentId = model.DoctorBranchDepartmentId!.Value,
            ExceptionType = model.ExceptionType,
            StartDate = model.StartDate.Date,
            EndDate = model.EndDate.Date,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            Reason = model.Reason.Trim(),
            Status = ScheduleExceptionStatus.Pending,
            CreatedAt = DateTime.Now
        };

        await _exceptionFacade.AddAsync(entity);

        TempData["SuccessMessage"] = "Leave request created. Status: Pending (needs approval).";
        return RedirectToAction(nameof(Index));
    }

    // POST /admin/schedule-exceptions/approve/4
    [HttpPost("approve/{id:int}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(int id) =>
        ChangeStatusAsync(id, ScheduleExceptionStatus.Approved,
            new[] { ScheduleExceptionStatus.Pending }, setApprover: true);

    // POST /admin/schedule-exceptions/reject/4
    [HttpPost("reject/{id:int}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(int id) =>
        ChangeStatusAsync(id, ScheduleExceptionStatus.Rejected,
            new[] { ScheduleExceptionStatus.Pending }, setApprover: true);

    // POST /admin/schedule-exceptions/cancel/4
    [HttpPost("cancel/{id:int}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel(int id) =>
        ChangeStatusAsync(id, ScheduleExceptionStatus.Cancelled,
            new[] { ScheduleExceptionStatus.Pending, ScheduleExceptionStatus.Approved }, setApprover: false);

    private async Task<IActionResult> ChangeStatusAsync(
        int id, string newStatus, string[] allowedFrom, bool setApprover)
    {
        var entity = await _exceptionFacade.GetByIdAsync(id);

        if (entity is null)
        {
            return NotFound();
        }

        if (!allowedFrom.Contains(entity.Status))
        {
            TempData["ErrorMessage"] = $"A {entity.Status} request cannot be changed to {newStatus}.";
            return RedirectToAction(nameof(Index));
        }

        // Task 27 (BR-02): no booked patient may be left without a doctor.
        if (newStatus == ScheduleExceptionStatus.Approved)
        {
            var booked = await _exceptionFacade.GetBookedAppointmentsAsync(entity);

            if (booked.Count > 0)
            {
                TempData["ErrorMessage"] =
                    $"Not approved: {booked.Count} booked appointment(s) fall in this leave. Move or cancel them first, then approve.";
                return RedirectToAction(nameof(Index));
            }
        }

        entity.Status = newStatus;

        if (setApprover)
        {
            entity.ApprovedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        await _exceptionFacade.UpdateAsync(entity);

        TempData["SuccessMessage"] = $"Leave request {newStatus.ToLower()}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDropdownsAsync(int? selectedAssignmentId, string selectedType)
    {
        var scope = await HttpContext.BranchScopeAsync();

        ViewBag.Assignments = (await _assignmentFacade.GetAllAsync())
            .Where(x => x.IsActive && (x.Doctor?.IsActive ?? false))
            .Where(x => scope.CanSee(x.BranchDepartment?.BranchId))
            .OrderBy(x => x.Doctor?.FullName)
            .Select(x => new SelectListItem
            {
                Value = x.DoctorBranchDepartmentId.ToString(),
                Text = $"{x.Doctor?.FullName} - {x.BranchDepartment?.Branch?.BranchName} - " +
                       $"{x.BranchDepartment?.Department?.DepartmentName}",
                Selected = x.DoctorBranchDepartmentId == selectedAssignmentId
            })
            .ToList();

        ViewBag.Types = ScheduleExceptionTypes.All
            .Select(t => new SelectListItem
            {
                Value = t,
                Text = ScheduleExceptionTypes.DisplayName(t),
                Selected = t == selectedType
            })
            .ToList();
    }
}
