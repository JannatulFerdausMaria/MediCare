using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Task 25 (FR-04): holidays of a branch. No slot can be booked on a holiday.
/// URL: /admin/branch-holidays   (Admin: every branch. Branch Manager: own branches.)
/// </summary>
[Authorize(Roles = AppRoles.SystemAdministrator + "," + AppRoles.BranchManager)]
[BranchGuard(BranchRecord.Branch, "branchId")]
[Route(UrlRewrite.AdminUrl.BranchHolidays)]
public class BranchHolidayController : Controller
{
    private readonly IBranchHolidayFacade _holidayFacade;
    private readonly IBranchFacade _branchFacade;

    public BranchHolidayController(IBranchHolidayFacade holidayFacade, IBranchFacade branchFacade)
    {
        _holidayFacade = holidayFacade;
        _branchFacade = branchFacade;
    }

    // GET /admin/branch-holidays?branchId=1&past=true
    [HttpGet("")]
    public async Task<IActionResult> Index(int? branchId, bool past = false)
    {
        var scope = await HttpContext.BranchScopeAsync();
        var branchIds = branchId.HasValue ? new[] { branchId.Value } : scope.Branches;

        return View(new BranchHolidayListViewModel
        {
            BranchId = branchId,
            Past = past,
            Branches = await BranchListAsync(branchId.HasValue ? new[] { branchId.Value } : Array.Empty<int>()),
            Items = await _holidayFacade.GetListAsync(branchIds, past)
        });
    }

    // GET /admin/branch-holidays/create?branchId=1
    [HttpGet("create")]
    public async Task<IActionResult> Create(int? branchId)
    {
        var model = new BranchHolidayFormViewModel();
        if (branchId.HasValue) model.BranchIds.Add(branchId.Value);

        model.Branches = await BranchListAsync(model.BranchIds);

        // Only one branch: it is already ticked.
        if (model.Branches.Count == 1) model.Branches[0].Selected = true;

        return View("Form", model);
    }

    // POST /admin/branch-holidays/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BranchHolidayFormViewModel model)
    {
        model.BranchHolidayId = 0;
        model.Branches = await BranchListAsync(model.BranchIds);

        // The list holds only active branches of this user, so a changed form cannot reach another branch.
        if (model.BranchIds.Any(id => model.Branches.All(b => b.Value != id.ToString())))
        {
            ModelState.AddModelError(nameof(model.BranchIds), "You can only add holidays to your own active branches.");
        }

        if (!ModelState.IsValid) return View("Form", model);

        var result = await _holidayFacade.AddRangeAsync(new BranchHolidayInput
        {
            BranchIds = model.BranchIds,
            HolidayName = model.HolidayName,
            FromDate = model.FromDate,
            ToDate = model.ToDate ?? model.FromDate,
            Description = model.Description
        }, model.Confirmed);

        return Finish(result, model);
    }

    // GET /admin/branch-holidays/5/edit
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var (row, stop) = await FindAsync(id);
        if (row is null) return stop!;

        if (row.HolidayDate.Date < DateTime.Today)
        {
            TempData["ErrorMessage"] = "A past holiday cannot be changed.";
            return RedirectToAction(nameof(Index));
        }

        return View("Form", new BranchHolidayFormViewModel
        {
            BranchHolidayId = row.BranchHolidayId,
            BranchName = await BranchNameAsync(row.BranchId),
            HolidayName = row.HolidayName,
            FromDate = row.HolidayDate,
            Description = row.Description
        });
    }

    // POST /admin/branch-holidays/5/edit
    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BranchHolidayFormViewModel model)
    {
        var (row, stop) = await FindAsync(id);
        if (row is null) return stop!;

        model.BranchHolidayId = id;
        model.BranchName = await BranchNameAsync(row.BranchId);

        if (!ModelState.IsValid) return View("Form", model);

        var result = await _holidayFacade.EditAsync(id, model.HolidayName, model.FromDate, model.Description, model.Confirmed);
        return Finish(result, model);
    }

    // POST /admin/branch-holidays/5/remove
    [HttpPost("{id:int}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var (row, stop) = await FindAsync(id);
        if (row is null) return stop!;

        var result = await _holidayFacade.RemoveAsync(id);

        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Success ? result.Message : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Finish(BranchTimeResult result, BranchHolidayFormViewModel model)
    {
        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        model.Affected = result.Affected;
        result.Errors.ForEach(e => ModelState.AddModelError(string.Empty, e));
        return View("Form", model);
    }

    // The holiday, or the answer to send when it does not exist / belongs to another branch.
    private async Task<(BranchHoliday? Row, IActionResult? Stop)> FindAsync(int id)
    {
        var row = await _holidayFacade.GetByIdAsync(id);

        if (row is null || !row.IsActive) return (null, NotFound());

        return await HttpContext.CanAccessAsync(BranchRecord.Branch, row.BranchId)
            ? (row, null)
            : (null, Forbid());
    }

    private async Task<string?> BranchNameAsync(int branchId) =>
        (await _branchFacade.GetByIdAsync(branchId))?.BranchName;

    private async Task<List<SelectListItem>> BranchListAsync(IReadOnlyCollection<int> selected)
    {
        var scope = await HttpContext.BranchScopeAsync();

        return (await _branchFacade.GetAllAsync())
            .Where(b => b.IsActive && scope.CanSee(b.BranchId))
            .OrderBy(b => b.BranchName)
            .Select(b => new SelectListItem(b.BranchName, b.BranchId.ToString(), selected.Contains(b.BranchId)))
            .ToList();
    }
}
