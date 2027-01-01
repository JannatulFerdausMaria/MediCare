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
/// Task 25 (FR-04): weekly working hours of a branch.
/// A doctor's slots outside these hours cannot be booked.
/// URL: /admin/branch-hours   (Admin: every branch. Branch Manager: own branches.)
/// </summary>
[Authorize(Roles = AppRoles.SystemAdministrator + "," + AppRoles.BranchManager)]
[BranchGuard(BranchRecord.Branch, "branchId")]
[Route(UrlRewrite.AdminUrl.BranchHours)]
public class BranchWorkingHourController : Controller
{
    private readonly IBranchWorkingHourFacade _hourFacade;
    private readonly IBranchFacade _branchFacade;

    public BranchWorkingHourController(IBranchWorkingHourFacade hourFacade, IBranchFacade branchFacade)
    {
        _hourFacade = hourFacade;
        _branchFacade = branchFacade;
    }

    // GET /admin/branch-hours?branchId=1
    [HttpGet("")]
    public async Task<IActionResult> Index(int? branchId)
    {
        var model = new BranchHoursViewModel { BranchId = branchId };
        await LoadAsync(model);

        if (branchId.HasValue && model.BranchId is null)
        {
            return NotFound();
        }

        if (model.BranchId.HasValue)
        {
            model.Days = await _hourFacade.GetWeekAsync(model.BranchId.Value);
        }

        return View(model);
    }

    // POST /admin/branch-hours?branchId=1
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int branchId, BranchHoursViewModel model)
    {
        model.BranchId = branchId;
        await LoadAsync(model);

        if (model.BranchId is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _hourFacade.SaveWeekAsync(branchId, model.Days, model.Confirmed);

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction(nameof(Index), new { branchId });
            }

            model.Affected = result.Affected;
            result.Errors.ForEach(e => ModelState.AddModelError(string.Empty, e));
        }

        return View(nameof(Index), model);
    }

    // Fills the dropdown. BranchId stays only when it is an active branch the user may see.
    private async Task LoadAsync(BranchHoursViewModel model)
    {
        var scope = await HttpContext.BranchScopeAsync();

        var branches = (await _branchFacade.GetAllAsync())
            .Where(b => b.IsActive && scope.CanSee(b.BranchId))
            .OrderBy(b => b.BranchName)
            .ToList();

        // Only one branch: open it directly.
        model.BranchId ??= branches.Count == 1 ? branches[0].BranchId : null;

        if (branches.All(b => b.BranchId != model.BranchId))
        {
            model.BranchId = null;
        }

        model.Branches = branches
            .Select(b => new SelectListItem(b.BranchName, b.BranchId.ToString(), b.BranchId == model.BranchId))
            .ToList();

        if (model.BranchId.HasValue)
        {
            model.OutsideSchedules = await _hourFacade.GetSchedulesOutsideHoursAsync(model.BranchId.Value);
        }
    }
}
