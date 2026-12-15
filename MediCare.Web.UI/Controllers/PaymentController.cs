using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Payment &amp; Refund (FR-47 to FR-50): take cash / card / mobile payment (full or partial), start an online
/// payment, money receipt, refund request and approval, day's collection, gateway (webhook) log.
/// URL: /staff/payments
/// Receptionist / Branch Manager / Admin. Refund approval and the gateway log: Branch Manager / Admin.
/// Payment forms are on the invoice screen (/staff/invoices/{id}); they post here and go back there.
/// </summary>
[Authorize(Roles = AppRoles.BillingDesk)]
[Route(UrlRewrite.StaffUrl.Payments)]
// Task 22 (FR-03): staff with branches (UserBranch) see and change only payments / refunds of their branches.
[BranchGuard(BranchRecord.Invoice, "invoiceId")]
[BranchGuard(BranchRecord.Payment, "paymentId")]
[BranchGuard(BranchRecord.Refund, "refundId")]
public class PaymentController : Controller
{
    private readonly IPaymentFacade _paymentFacade;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public PaymentController(IPaymentFacade paymentFacade, UserManager<ApplicationUser> userManager,
                             IConfiguration configuration, IWebHostEnvironment environment)
    {
        _paymentFacade = paymentFacade;
        _userManager = userManager;
        _configuration = configuration;
        _environment = environment;
    }

    // GET /staff/payments?date=2026-12-06&method=Cash&status=Successful&q=rahim
    [HttpGet("")]
    public async Task<IActionResult> Index(DateTime? date, string? method, string? status, string? q, bool all = false)
    {
        var model = new PaymentListViewModel
        {
            Date = all || !string.IsNullOrWhiteSpace(q) ? date : (date ?? DateTime.Today),
            Method = PaymentMethod.All.Contains(method) ? method : null,
            Status = PaymentStatus.All.Contains(status) ? status : null,
            Search = string.IsNullOrWhiteSpace(q) ? null : q.Trim()
        };

        var scope = await HttpContext.BranchScopeAsync();

        model.Items = (await _paymentFacade.SearchAsync(model.Date, model.Method, model.Status, model.Search))
            .Where(p => scope.CanSee(p.Invoice?.BranchId))
            .ToList();

        if (model.Date.HasValue)
        {
            model.RefundsCompleted = (await _paymentFacade.GetRefundsAsync(model.Date, RefundStatus.Completed))
                .Where(r => scope.CanSee(r.Payment?.Invoice?.BranchId))
                .ToList();
        }

        return View(model);
    }

    // GET /staff/payments/refunds?status=Requested
    [HttpGet("refunds")]
    public async Task<IActionResult> Refunds(string? status = RefundStatus.Requested)
    {
        var me = Me();
        var model = new RefundListViewModel
        {
            Status = RefundStatus.All.Contains(status) ? status : null,
            CurrentUserId = me.UserId,
            CanApprove = me.IsApprover
        };

        var scope = await HttpContext.BranchScopeAsync();
        model.Items = (await _paymentFacade.GetRefundsAsync(null, model.Status))
            .Where(r => scope.CanSee(r.Payment?.Invoice?.BranchId))
            .ToList();
        return View(model);
    }

    // GET /staff/payments/gateway-log
    [HttpGet("gateway-log")]
    [Authorize(Roles = AppRoles.BillingApprover)]
    public async Task<IActionResult> GatewayLog()
    {
        return View(await _paymentFacade.GetGatewayLogAsync(200));
    }

    // POST /staff/payments/invoice/5/take   (cash / card / mobile banking)
    [HttpPost("invoice/{invoiceId:long}/take")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Take(long invoiceId, decimal amount, string method, string? reference, string? idempotencyKey)
    {
        var result = await _paymentFacade.RecordDeskPaymentAsync(invoiceId, amount, method, reference, idempotencyKey, Me());
        return BackToInvoice(result, invoiceId);
    }

    // POST /staff/payments/invoice/5/online   (opens the sandbox gateway; for a patient paying at the desk by link / QR)
    [HttpPost("invoice/{invoiceId:long}/online")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartOnline(long invoiceId, decimal amount, string? idempotencyKey)
    {
        if (!PaymentHelper.SandboxEnabled(_configuration, _environment))
        {
            TempData["ErrorMessage"] = "Online payment is switched off.";
            return RedirectToInvoice(invoiceId);
        }

        var result = await _paymentFacade.StartOnlineAsync(invoiceId, amount, idempotencyKey, Me(), null);

        if (!result.Success) return BackToInvoice(result, invoiceId);

        return RedirectToAction("Checkout", "SandboxGateway", new { sessionId = result.Payment!.GatewayTxnId, from = "staff" });
    }

    // POST /staff/payments/12/refund
    [HttpPost("{paymentId:long}/refund")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestRefund(long paymentId, decimal amount, string? reason)
    {
        var result = await _paymentFacade.RequestRefundAsync(paymentId, amount, reason, Me());
        return BackToInvoice(result, result.InvoiceId);
    }

    // POST /staff/payments/refunds/3/approve
    [HttpPost("refunds/{refundId:long}/approve")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.BillingApprover)]
    public async Task<IActionResult> ApproveRefund(long refundId, string? note, string? back)
    {
        var result = await _paymentFacade.ApproveRefundAsync(refundId, note, Me());
        return back == "refunds" ? BackToRefunds(result) : BackToInvoice(result, result.InvoiceId);
    }

    // POST /staff/payments/refunds/3/reject   (approver rejects, or the requester withdraws)
    [HttpPost("refunds/{refundId:long}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectRefund(long refundId, string? reason, string? back)
    {
        var result = await _paymentFacade.RejectRefundAsync(refundId, reason, Me());
        return back == "refunds" ? BackToRefunds(result) : BackToInvoice(result, result.InvoiceId);
    }

    // GET /staff/payments/12/receipt
    [HttpGet("{paymentId:long}/receipt")]
    public async Task<IActionResult> Receipt(long paymentId)
    {
        var payment = await _paymentFacade.GetReceiptAsync(paymentId);

        if (payment is null) return NotFound();

        if (payment.Status != PaymentStatus.Successful)
        {
            TempData["ErrorMessage"] = "A receipt is only for a successful payment.";
            return RedirectToInvoice(payment.InvoiceId);
        }

        return View(new ReceiptViewModel
        {
            Payment = payment,
            BackUrl = Url.Action("Details", "Invoice", new { id = payment.InvoiceId })!
        });
    }

    // ---------------- Helpers ----------------

    private BillingUser Me()
        => BillingHelper.ToBillingUser(User, _userManager.GetUserId(User)!, HttpContext.Connection.RemoteIpAddress?.ToString());

    private IActionResult BackToInvoice(PaymentResult result, long invoiceId)
    {
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return invoiceId > 0 ? RedirectToInvoice(invoiceId) : RedirectToAction(nameof(Index));
    }

    private IActionResult BackToRefunds(PaymentResult result)
    {
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Refunds));
    }

    private IActionResult RedirectToInvoice(long invoiceId)
        => RedirectToAction("Details", "Invoice", new { id = invoiceId });
}
