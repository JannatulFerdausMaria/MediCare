
using MediCare.Entities;
using MediCare.Facade.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

[Authorize(Roles = "SystemAdministrator")]
[Route("Department")]
public class DepartmentController : Controller
{
    private readonly IDepartmentFacade _departmentFacade;

    public DepartmentController(IDepartmentFacade departmentFacade)
    {
        _departmentFacade = departmentFacade;
    }

    // Display all active departments.
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var departments = await _departmentFacade.GetAllAsync();
        return View(departments);
    }

    // Display the department creation form.
    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View();
    }

    // Save a new department.
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Department department)
    {
        if (!ModelState.IsValid)
            return View(department);

        await _departmentFacade.AddAsync(department);

        TempData["SuccessMessage"] = "Department created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Display the department editing form.
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var department = await _departmentFacade.GetByIdAsync(id);

        if (department == null)
            return NotFound();

        return View(department);
    }

    // Save department changes.
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Department model)
    {
        if (id != model.DepartmentId)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var existingDepartment =
            await _departmentFacade.GetByIdAsync(id);

        if (existingDepartment == null)
            return NotFound();

        existingDepartment.DepartmentCode = model.DepartmentCode;
        existingDepartment.DepartmentName = model.DepartmentName;
        existingDepartment.Description = model.Description;

        await _departmentFacade.UpdateAsync(existingDepartment);

        TempData["SuccessMessage"] = "Department updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Deactivate a department without permanently deleting it.
    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var department = await _departmentFacade.GetByIdAsync(id);

        if (department == null)
            return NotFound();

        await _departmentFacade.DeleteAsync(id);

        TempData["SuccessMessage"] = "Department deactivated successfully.";

        return RedirectToAction(nameof(Index));
    }
}
