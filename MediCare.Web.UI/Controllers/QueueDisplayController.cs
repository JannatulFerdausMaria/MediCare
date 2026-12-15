using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Waiting-room display (TV screen): "Now serving" and next token numbers for each doctor.
/// Shows token numbers only, never patient names. Reloads itself every few seconds.
/// Open it on the waiting-room PC while logged in as any staff user.
/// URL: /staff/queue-display?branchId=1
/// Task 22 (FR-03): staff with branches (UserBranch) can open only their branches' display.
/// </summary>
[Authorize(Roles = AppRoles.AllStaff)]
[BranchGuard(BranchRecord.Branch, "branchId")]
[Route(UrlRewrite.StaffUrl.QueueDisplay)]
public class QueueDisplayController : Controller
{
    private readonly IQueueTokenFacade _queueFacade;
    private readonly IBranchFacade _branchFacade;

    public QueueDisplayController(IQueueTokenFacade queueFacade, IBranchFacade branchFacade)
    {
        _queueFacade = queueFacade;
        _branchFacade = branchFacade;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int? branchId)
    {
        var scope = await HttpContext.BranchScopeAsync();

        var branches = (await _branchFacade.GetAllAsync())
            .Where(b => b.IsActive && scope.CanSee(b.BranchId))
            .OrderBy(b => b.BranchName)
            .ToList();

        // A branch-scoped user never sees the "all branches" board: open their (first) branch.
        if (!scope.AllBranches && !branchId.HasValue)
        {
            branchId = branches.FirstOrDefault()?.BranchId;
        }

        ViewBag.Branches = branches
            .Select(b => new SelectListItem(b.BranchName, b.BranchId.ToString(), b.BranchId == branchId))
            .ToList();
        ViewBag.BranchId = branchId;
        ViewBag.BranchName = branches.FirstOrDefault(b => b.BranchId == branchId)?.BranchName;

        if (!scope.AllBranches && !branchId.HasValue)
        {
            return View(new List<QueueDisplayItem>());   // no branch given yet
        }

        return View(await _queueFacade.GetDisplayAsync(branchId));
    }
}
