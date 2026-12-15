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
/// Price list per branch (BranchService table): dressing, injection, ECG, lab tests ...
/// The invoice screen takes the price from here, so the desk cannot type a different price.
/// Rows are never deleted, only turned off (old invoices keep their own text and price).
/// URL: /admin/service-prices   (Admin, Branch Manager)
/// </summary>
[Authorize(Roles = AppRoles.BillingApprover)]
[Route(UrlRewrite.AdminUrl.ServicePrices)]
// Task 22 (FR-03): a Branch Manager edits the price list of their own branches only.
[BranchGuard(BranchRecord.BranchService)]
[BranchGuard(BranchRecord.Branch, "branchId")]
public class ServicePriceController : Controller
{
    private readonly IBranchServiceFacade _serviceFacade;
    private readonly IBranchFacade _branchFacade;

    public ServicePriceController(IBranchServiceFacade serviceFacade, IBranchFacade branchFacade)
    {
        _serviceFacade = serviceFacade;
        _branchFacade = branchFacade;
    }

    // GET /admin/service-prices?branchId=1
    [HttpGet("")]
    public async Task<IActionResult> Index(int? branchId)
    {
        var model = new ServicePriceListViewModel
        {
            BranchId = branchId,
            Branches = await BranchListAsync(branchId),
            Items = await _serviceFacade.GetListAsync(branchId)
        };

        var scope = await HttpContext.BranchScopeAsync();
        model.Items = model.Items.Where(x => scope.CanSee(x.BranchId)).ToList();

        return View(model);
    }

    // GET /admin/service-prices/create
    [HttpGet("create")]
    public async Task<IActionResult> Create(int? branchId)
    {
        var model = new ServicePriceFormViewModel { BranchId = branchId ?? 0 };
        model.Branches = await BranchListAsync(model.BranchId);
        return View("Form", model);
    }

    // POST /admin/service-prices/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServicePriceFormViewModel model)
    {
        model.BranchServiceId = 0;
        return await SaveAsync(model);
    }

    // GET /admin/service-prices/5/edit
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var row = await _serviceFacade.GetByIdAsync(id);
        if (row is null) return NotFound();

        var branch = await _branchFacade.GetByIdAsync(row.BranchId);

        return View("Form", new ServicePriceFormViewModel
        {
            BranchServiceId = row.BranchServiceId,
            BranchId = row.BranchId,
            BranchName = branch?.BranchName,
            ServiceCode = row.ServiceCode,
            ServiceName = row.ServiceName,
            Description = row.Description,
            BasePrice = row.BasePrice
        });
    }

    // POST /admin/service-prices/5/edit
    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServicePriceFormViewModel model)
    {
        model.BranchServiceId = id;
        return await SaveAsync(model);
    }

    // POST /admin/service-prices/5/active
    [HttpPost("{id:int}/active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool isActive, int? branchId)
    {
        if (!await _serviceFacade.SetActiveAsync(id, isActive)) return NotFound();

        TempData["SuccessMessage"] = isActive ? "Service turned on." : "Service turned off. It is no longer offered on new invoices.";
        return RedirectToAction(nameof(Index), new { branchId });
    }

    private async Task<IActionResult> SaveAsync(ServicePriceFormViewModel model)
    {
        string? error = null;

        // Task 22: the branch posted in the form must be one of the user's branches.
        if (!await HttpContext.CanAccessAsync(BranchRecord.Branch, model.BranchId))
        {
            ModelState.AddModelError(nameof(model.BranchId), "You can only change prices of your own branch.");
        }

        if (ModelState.IsValid)
        {
            error = await _serviceFacade.SaveAsync(new BranchService
            {
                BranchServiceId = model.BranchServiceId,
                BranchId = model.BranchId,
                ServiceCode = model.ServiceCode,
                ServiceName = model.ServiceName,
                Description = model.Description,
                BasePrice = model.BasePrice
            });

            if (error is null)
            {
                TempData["SuccessMessage"] = $"{model.ServiceName} saved.";
                return RedirectToAction(nameof(Index), new { branchId = model.BranchId });
            }

            ModelState.AddModelError(string.Empty, error);
        }

        if (model.BranchServiceId == 0)
        {
            model.Branches = await BranchListAsync(model.BranchId);
        }
        else
        {
            var row = await _serviceFacade.GetByIdAsync(model.BranchServiceId);
            model.BranchId = row?.BranchId ?? model.BranchId;
            model.BranchName = (await _branchFacade.GetByIdAsync(model.BranchId))?.BranchName;
        }

        return View("Form", model);
    }

    private async Task<List<SelectListItem>> BranchListAsync(int? selected)
    {
        var scope = await HttpContext.BranchScopeAsync();

        return (await _branchFacade.GetAllAsync())
            .Where(b => b.IsActive && scope.CanSee(b.BranchId))
            .OrderBy(b => b.BranchName)
            .Select(b => new SelectListItem(b.BranchName, b.BranchId.ToString(), b.BranchId == selected))
            .ToList();
    }
}
