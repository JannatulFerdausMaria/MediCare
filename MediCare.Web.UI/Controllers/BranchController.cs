
using MediCare.Entities;
using MediCare.Facade.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

[Authorize(Roles = "SystemAdministrator")]
[Route("admin/branches")]
public class BranchController : Controller
{
    private readonly IBranchFacade _branchFacade;

    public BranchController(IBranchFacade branchFacade)
    {
        _branchFacade = branchFacade;
    }

    // Display all active branches.
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var branches = await _branchFacade.GetAllAsync();

        return View(branches);
    }

    // Display the branch creation form.
    [HttpGet("create")]
    public IActionResult Create()
    {
        return View();
    }

    // Save a new branch.
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Branch branch)
    {
        if (!ModelState.IsValid)
            return View(branch);

        await _branchFacade.AddAsync(branch);

        TempData["SuccessMessage"] = "Branch created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Display the branch editing form.
    [HttpGet("edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var branch = await _branchFacade.GetByIdAsync(id);

        if (branch == null)
            return NotFound();

        return View(branch);
    }

    // Save branch changes.
    [HttpPost("edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Branch model)
    {
        if (id != model.BranchId)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var existingBranch = await _branchFacade.GetByIdAsync(id);

        if (existingBranch == null)
            return NotFound();

        existingBranch.BranchCode = model.BranchCode;
        existingBranch.BranchName = model.BranchName;
        existingBranch.BranchType = model.BranchType;
        existingBranch.Phone = model.Phone;
        existingBranch.Email = model.Email;
        existingBranch.AddressLine = model.AddressLine;
        existingBranch.City = model.City;
        existingBranch.District = model.District;
        existingBranch.PostalCode = model.PostalCode;

        await _branchFacade.UpdateAsync(existingBranch);

        TempData["SuccessMessage"] = "Branch updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Soft delete a branch.
    [HttpPost("delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var branch = await _branchFacade.GetByIdAsync(id);

        if (branch == null)
            return NotFound();

        await _branchFacade.DeleteAsync(id);

        TempData["SuccessMessage"] = "Branch deactivated successfully.";

        return RedirectToAction(nameof(Index));
    }
}
