
using MediCare.Entities;
using MediCare.Facade.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Controllers;

[Authorize(Roles = "SystemAdministrator")]
[Route("BranchDepartment")]
public class BranchDepartmentController : Controller
{
    private readonly IBranchDepartmentFacade _branchDepartmentFacade;
    private readonly IBranchFacade _branchFacade;
    private readonly IDepartmentFacade _departmentFacade;

    public BranchDepartmentController(
        IBranchDepartmentFacade branchDepartmentFacade,
        IBranchFacade branchFacade,
        IDepartmentFacade departmentFacade)
    {
        _branchDepartmentFacade = branchDepartmentFacade;
        _branchFacade = branchFacade;
        _departmentFacade = departmentFacade;
    }

    // Display branch and department assignments.
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var assignments = await _branchDepartmentFacade.GetAllAsync();

        return View(assignments.Where(x => x.IsActive));
    }

    // Display the assignment creation form.
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadDropdowns();
        return View();
    }

    // Save a new branch-department assignment.
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BranchDepartment model)
    {
        var branches = await _branchFacade.GetAllAsync();
        var departments = await _departmentFacade.GetAllAsync();

        var branchExists = branches.Any(x =>
            x.BranchId == model.BranchId && x.IsActive);

        var departmentExists = departments.Any(x =>
            x.DepartmentId == model.DepartmentId && x.IsActive);

        if (!branchExists)
            ModelState.AddModelError("BranchId", "Please select an active branch.");

        if (!departmentExists)
            ModelState.AddModelError("DepartmentId", "Please select an active department.");

        var existingAssignments = await _branchDepartmentFacade.GetAllAsync();

        if (existingAssignments.Any(x =>
            x.BranchId == model.BranchId &&
            x.DepartmentId == model.DepartmentId &&
            x.IsActive))
        {
            ModelState.AddModelError("", "This department is already assigned to the selected branch.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdowns();
            return View(model);
        }

        model.IsActive = true;
        model.CreatedAt = DateTime.Now;

        await _branchDepartmentFacade.AddAsync(model);

        TempData["SuccessMessage"] =
            "Department assigned to branch successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Deactivate an assignment without deleting its database record.
    [HttpPost("Deactivate/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        var assignment = await _branchDepartmentFacade.GetByIdAsync(id);

        if (assignment == null || !assignment.IsActive)
            return NotFound();

        assignment.IsActive = false;

        await _branchDepartmentFacade.UpdateAsync(assignment);

        TempData["SuccessMessage"] =
            "Branch-department assignment deactivated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Load active branches and departments for dropdowns.
    private async Task LoadDropdowns()
    {
        var branches = await _branchFacade.GetAllAsync();
        var departments = await _departmentFacade.GetAllAsync();

        ViewBag.Branches = new SelectList(
            branches.Where(x => x.IsActive),
            "BranchId",
            "BranchName");

        ViewBag.Departments = new SelectList(
            departments.Where(x => x.IsActive),
            "DepartmentId",
            "DepartmentName");
    }
}
