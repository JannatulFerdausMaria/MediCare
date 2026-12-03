
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Web.UI.Models;

namespace MediCare.Web.UI.Controllers;

[Authorize(Roles = "SystemAdministrator")]
[Route("DoctorBranchDepartment")]
public class DoctorBranchDepartmentController : Controller
{
    private readonly IDoctorBranchDepartmentFacade _assignmentFacade;
    private readonly IDoctorFacade _doctorFacade;
    private readonly IBranchDepartmentFacade _branchDepartmentFacade;

    public DoctorBranchDepartmentController(
        IDoctorBranchDepartmentFacade assignmentFacade,
        IDoctorFacade doctorFacade,
        IBranchDepartmentFacade branchDepartmentFacade)
    {
        _assignmentFacade = assignmentFacade;
        _doctorFacade = doctorFacade;
        _branchDepartmentFacade = branchDepartmentFacade;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var assignments = await _assignmentFacade.GetAllAsync();

        var activeAssignments = assignments
            .Where(x => x.IsActive)
            .OrderBy(x => x.Doctor?.FullName)
            .ToList();

        return View(activeAssignments);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();
        return View(new DoctorBranchDepartmentCreateViewModel());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DoctorBranchDepartmentCreateViewModel model)
    {
        if (model.EndDate.HasValue && model.EndDate.Value.Date < model.StartDate.Date)
        {
            ModelState.AddModelError(nameof(model.EndDate),
                "End Date cannot be earlier than Start Date.");
        }

        var doctor = await _doctorFacade.GetByIdAsync(model.DoctorId);
        var branchDepartment = await _branchDepartmentFacade.GetByIdAsync(model.BranchDepartmentId);

        if (doctor is null || !doctor.IsActive)
        {
            ModelState.AddModelError(nameof(model.DoctorId),
                "Please select an active doctor.");
        }

        if (branchDepartment is null || !branchDepartment.IsActive)
        {
            ModelState.AddModelError(nameof(model.BranchDepartmentId),
                "Please select an active branch department.");
        }

        // Load all existing assignments (active and inactive) once.
        var existingAssignments = (await _assignmentFacade.GetAllAsync()).ToList();

        // The database has a UNIQUE index on (DoctorId, BranchDepartmentId).
        // So a pair can exist only once, even if it was deactivated earlier.
        var samePair = existingAssignments.FirstOrDefault(x =>
            x.DoctorId == model.DoctorId &&
            x.BranchDepartmentId == model.BranchDepartmentId);

        if (samePair is not null && samePair.IsActive)
        {
            ModelState.AddModelError(string.Empty,
                "This doctor is already assigned to this branch department.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model.DoctorId, model.BranchDepartmentId);
            return View(model);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // A doctor can have only one primary assignment.
        // If this one is primary, remove the primary flag from the others.
        if (model.IsPrimary)
        {
            var otherPrimaryIds = existingAssignments
                .Where(x =>
                    x.IsActive &&
                    x.IsPrimary &&
                    x.DoctorId == model.DoctorId &&
                    x.DoctorBranchDepartmentId != samePair?.DoctorBranchDepartmentId)
                .Select(x => x.DoctorBranchDepartmentId)
                .ToList();

            foreach (var otherId in otherPrimaryIds)
            {
                var other = await _assignmentFacade.GetByIdAsync(otherId);

                if (other is not null)
                {
                    other.IsPrimary = false;
                    other.UpdatedAt = DateTime.Now;
                    await _assignmentFacade.UpdateAsync(other);
                }
            }
        }

        if (samePair is not null)
        {
            // Reactivate the old (inactive) row instead of inserting a duplicate.
            var oldAssignment = await _assignmentFacade.GetByIdAsync(
                samePair.DoctorBranchDepartmentId);

            if (oldAssignment is null)
            {
                return NotFound();
            }

            oldAssignment.IsActive = true;
            oldAssignment.IsPrimary = model.IsPrimary;
            oldAssignment.StartDate = model.StartDate;
            oldAssignment.EndDate = model.EndDate;
            oldAssignment.AssignedByUserId = currentUserId;
            oldAssignment.UpdatedAt = DateTime.Now;

            await _assignmentFacade.UpdateAsync(oldAssignment);

            TempData["SuccessMessage"] = "Doctor assignment reactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        var entity = new DoctorBranchDepartment
        {
            DoctorId = model.DoctorId,
            BranchDepartmentId = model.BranchDepartmentId,
            IsPrimary = model.IsPrimary,
            IsActive = true,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            AssignedByUserId = currentUserId,
            CreatedAt = DateTime.Now
        };

        await _assignmentFacade.AddAsync(entity);

        TempData["SuccessMessage"] = "Doctor assignment created successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Deactivate/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        var entity = await _assignmentFacade.GetByIdAsync(id);

        if (entity is null)
        {
            return NotFound();
        }

        entity.IsActive = false;
        entity.UpdatedAt = DateTime.Now;

        await _assignmentFacade.UpdateAsync(entity);

        TempData["SuccessMessage"] = "Doctor assignment deactivated successfully.";

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDropdownsAsync(
        int? selectedDoctorId = null,
        int? selectedBranchDepartmentId = null)
    {
        var doctors = await _doctorFacade.GetAllAsync();

        ViewBag.Doctors = new SelectList(
            doctors.Where(x => x.IsActive).OrderBy(x => x.FullName),
            "DoctorId",
            "FullName",
            selectedDoctorId);

        var branchDepartments = await _branchDepartmentFacade.GetAllAsync();

        ViewBag.BranchDepartments = branchDepartments
            .Where(x => x.IsActive)
            .Select(x => new SelectListItem
            {
                Value = x.BranchDepartmentId.ToString(),
                Text = $"{x.Branch?.BranchName ?? $"Branch #{x.BranchId}"} - " +
                       $"{x.Department?.DepartmentName ?? $"Department #{x.DepartmentId}"}",
                Selected = x.BranchDepartmentId == selectedBranchDepartmentId
            })
            .ToList();
    }
}
