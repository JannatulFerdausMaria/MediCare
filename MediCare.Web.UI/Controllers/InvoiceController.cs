using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Billing &amp; Invoice (FR-45, FR-46): make an invoice for a visit, add items, discount with approval,
/// finalize (locked), print, cancel with a reason.
/// URL: /staff/invoices
/// Receptionist / Branch Manager / Admin. Discount approval and cancelling a finalized invoice: Branch Manager / Admin.
/// Task 22 (FR-03): staff with branches (UserBranch) see and change only invoices of their branches.
/// </summary>
[Authorize(Roles = AppRoles.BillingDesk)]
[BranchGuard(BranchRecord.Invoice)]
[BranchGuard(BranchRecord.Appointment, "appointmentId")]
[BranchGuard(BranchRecord.BranchService, "branchServiceId")]
[Route(UrlRewrite.StaffUrl.Invoices)]
public class InvoiceController : Controller
{
    private readonly IInvoiceFacade _invoiceFacade;
    private readonly IInsuranceClaimFacade _claimFacade;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public InvoiceController(IInvoiceFacade invoiceFacade, IInsuranceClaimFacade claimFacade, UserManager<ApplicationUser> userManager,
                             IConfiguration configuration, IWebHostEnvironment environment)
    {
        _invoiceFacade = invoiceFacade;
        _claimFacade = claimFacade;
        _userManager = userManager;
        _configuration = configuration;
        _environment = environment;
    }

    // GET /staff/invoices?date=2026-12-06&status=Unpaid&q=rahim
    [HttpGet("")]
    public async Task<IActionResult> Index(DateTime? date, string? status, string? q, bool all = false)
    {
        var model = new InvoiceListViewModel
        {
            Date = all || !string.IsNullOrWhiteSpace(q) ? date : (date ?? DateTime.Today),
            Status = InvoiceStatus.All.Contains(status) ? status : null,
            Search = string.IsNullOrWhiteSpace(q) ? null : q.Trim()
        };

        var scope = await HttpContext.BranchScopeAsync();
        model.Items = (await _invoiceFacade.SearchAsync(model.Date, model.Status, model.Search, null))
            .Where(i => scope.CanSee(i.BranchId))
            .ToList();
        return View(model);
    }

    // GET /staff/invoices/to-bill?date=2026-12-06
    [HttpGet("to-bill")]
    public async Task<IActionResult> ToBill(DateTime? date)
    {
        var model = new ToBillViewModel { Date = (date ?? DateTime.Today).Date };
        model.Appointments = await HttpContext.FilterByBranchAsync(BranchRecord.Appointment,
            await _invoiceFacade.GetAppointmentsToBillAsync(model.Date, null), a => a.AppointmentId);
        return View(model);
    }

    // GET /staff/invoices/approvals
    [HttpGet("approvals")]
    [Authorize(Roles = AppRoles.BillingApprover)]
    public async Task<IActionResult> Approvals()
    {
        var model = new InvoiceListViewModel { Status = InvoiceStatus.PendingApproval };
        var scope = await HttpContext.BranchScopeAsync();
        model.Items = (await _invoiceFacade.SearchAsync(null, InvoiceStatus.PendingApproval, null, null))
            .Where(i => scope.CanSee(i.BranchId))
            .ToList();
        return View(model);
    }

    // POST /staff/invoices/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(long appointmentId, DateTime? date)
    {
        var result = await _invoiceFacade.CreateForAppointmentAsync(appointmentId, Me());

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(ToBill), new { date = date?.ToString("yyyy-MM-dd") });
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.Invoice!.InvoiceId });
    }

    // GET /staff/invoices/5
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        var model = await ScreenAsync(id);
        return model is null ? NotFound() : View(model);
    }

    // POST /staff/invoices/5/items/service
    [HttpPost("{id:long}/items/service")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddService(long id, int branchServiceId, decimal quantity = 1)
    {
        return Back(await _invoiceFacade.AddServiceAsync(id, branchServiceId, quantity, Me()), id);
    }

    // POST /staff/invoices/5/items/manual
    [HttpPost("{id:long}/items/manual")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddManual(long id, ManualItemForm manualItem)
    {
        if (!ModelState.IsValid)
        {
            return await ShowAgainAsync(id, m => m.ManualItem = manualItem, "Quantity and price must be numbers (quantity 0.01 to 1000).");
        }

        var result = await _invoiceFacade.AddManualItemAsync(id, manualItem.ItemType, manualItem.Description ?? "",
                                                             manualItem.Quantity, manualItem.UnitPrice, Me());

        if (result.Success) return Back(result, id);

        return await ShowAgainAsync(id, m => m.ManualItem = manualItem, result.Error);
    }

    // POST /staff/invoices/5/items/consultation
    [HttpPost("{id:long}/items/consultation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddConsultation(long id)
    {
        return Back(await _invoiceFacade.AddConsultationFeeAsync(id, Me()), id);
    }

    // POST /staff/invoices/5/items/9/remove
    [HttpPost("{id:long}/items/{itemId:long}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveItem(long id, long itemId)
    {
        return Back(await _invoiceFacade.RemoveItemAsync(id, itemId, Me()), id);
    }

    // POST /staff/invoices/5/discount
    [HttpPost("{id:long}/discount")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Discount(long id, DiscountForm discount)
    {
        if (!ModelState.IsValid)
        {
            return await ShowAgainAsync(id, m => m.Discount = discount, "Discount must be a number.");
        }

        var result = await _invoiceFacade.ApplyDiscountAsync(id, discount.DiscountType, discount.Value, discount.Reason, Me());

        if (result.Success) return Back(result, id);

        return await ShowAgainAsync(id, m => m.Discount = discount, result.Error);
    }

    // POST /staff/invoices/5/discount/approve
    [HttpPost("{id:long}/discount/approve")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.BillingApprover)]
    public async Task<IActionResult> ApproveDiscount(long id, string? note)
    {
        return Back(await _invoiceFacade.ApproveDiscountAsync(id, note, Me()), id);
    }

    // POST /staff/invoices/5/discount/reject  (approver rejects, or the requester withdraws)
    [HttpPost("{id:long}/discount/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectDiscount(long id, string? reason)
    {
        return Back(await _invoiceFacade.RejectDiscountAsync(id, reason, Me()), id);
    }

    // POST /staff/invoices/5/finalize
    [HttpPost("{id:long}/finalize")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalizeInvoice(long id)
    {
        return Back(await _invoiceFacade.FinalizeAsync(id, Me()), id);
    }

    // POST /staff/invoices/5/cancel
    [HttpPost("{id:long}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(long id, string? reason)
    {
        return Back(await _invoiceFacade.CancelAsync(id, reason, Me()), id);
    }

    // GET /staff/invoices/5/print
    [HttpGet("{id:long}/print")]
    public async Task<IActionResult> Print(long id)
    {
        var details = await _invoiceFacade.GetDetailsAsync(id);

        if (details is null) return NotFound();

        if (details.Invoice.FinalizedAt is null)
        {
            TempData["ErrorMessage"] = "Finalize the invoice before printing.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new InvoicePrintViewModel
        {
            Details = details,
            BackUrl = Url.Action(nameof(Details), new { id })!
        });
    }

    // ---------------- Helpers ----------------

    private BillingUser Me()
        => BillingHelper.ToBillingUser(User, _userManager.GetUserId(User)!, HttpContext.Connection.RemoteIpAddress?.ToString());

    private async Task<InvoiceScreenViewModel?> ScreenAsync(long id)
    {
        var details = await _invoiceFacade.GetDetailsAsync(id);

        if (details is null) return null;

        var me = Me();
        var services = details.IsDraft
            ? await _invoiceFacade.GetServicesForBranchAsync(details.Invoice.BranchId)
            : new List<BranchService>();

        // Task 18: insurance box (claims + usable policies) once the invoice is finalized / was issued.
        InvoiceInsuranceInfo? insurance = null;
        var canUseInsurance = false;

        if (details.Invoice.FinalizedAt is not null || details.Invoice.InsuranceClaims.Any())
        {
            insurance = await _claimFacade.GetInvoiceInsuranceAsync(details);
            var viewer = await _claimFacade.GetViewerAsync(me, User.IsInRole(AppRoles.SystemAdministrator),
                                                           User.IsInRole(AppRoles.BranchManager), User.IsInRole(AppRoles.Receptionist))
                                           .WithBranchScopeAsync(HttpContext);
            canUseInsurance = viewer.CanSee(details.Invoice.BranchId);
        }

        return new InvoiceScreenViewModel
        {
            Details = details,
            Insurance = insurance,
            CanUseInsurance = canUseInsurance,
            DiscountLimit = await _invoiceFacade.GetDiscountLimitAsync(me.Roles),
            CanApprove = me.IsApprover,
            IsRequester = details.PendingDiscount?.RequestedByUserId == me.UserId,
            CurrentUserId = me.UserId,
            SandboxEnabled = PaymentHelper.SandboxEnabled(_configuration, _environment),
            Services = services
                .Select(s => new SelectListItem($"{s.ServiceName} ({s.ServiceCode}) - {BillingHelper.Money(s.BasePrice)}", s.BranchServiceId.ToString()))
                .ToList()
        };
    }

    private async Task<IActionResult> ShowAgainAsync(long id, Action<InvoiceScreenViewModel> keepInput, string? error)
    {
        var model = await ScreenAsync(id);
        if (model is null) return NotFound();

        keepInput(model);
        model.Error = error;
        return View(nameof(Details), model);
    }

    private IActionResult Back(BillingResult result, long id)
    {
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }
}
