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
/// Patient side of billing: own finalized invoices and the printable copy (download as PDF from the browser).
/// Drafts and invoices waiting for approval are never shown to the patient.
/// Task 11: pay online (full or part of the balance) through the gateway, and money receipts.
/// URL: /patient/invoices
/// </summary>
[Authorize(Roles = AppRoles.Patient)]
[Route(UrlRewrite.PatientUrl.Invoices)]
public class PatientInvoiceController : Controller
{
    private readonly IInvoiceFacade _invoiceFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly IPaymentFacade _paymentFacade;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public PatientInvoiceController(
        IInvoiceFacade invoiceFacade,
        IPatientFacade patientFacade,
        IPaymentFacade paymentFacade,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _invoiceFacade = invoiceFacade;
        _patientFacade = patientFacade;
        _paymentFacade = paymentFacade;
        _userManager = userManager;
        _configuration = configuration;
        _environment = environment;
    }

    // GET /patient/invoices
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        return View(await _invoiceFacade.GetForPatientAsync(patient.PatientId, finalizedOnly: true));
    }

    // GET /patient/invoices/5
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Print(long id)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var details = await _invoiceFacade.GetDetailsAsync(id);

        // Only own invoices, and only ones that were finalized.
        if (details is null ||
            details.Invoice.PatientId != patient.PatientId ||
            details.Invoice.FinalizedAt is null)
        {
            return NotFound();
        }

        return View("~/Views/Invoice/Print.cshtml", new InvoicePrintViewModel
        {
            Details = details,
            BackUrl = Url.Action(nameof(Index))!
        });
    }

    // GET /patient/invoices/5/pay   (invoice summary, payments, "Pay online" form)
    [HttpGet("{id:long}/pay")]
    public async Task<IActionResult> Pay(long id)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var details = await OwnInvoiceAsync(id, patient.PatientId);
        if (details is null) return NotFound();

        // Task 18: an open insurance claim holds its part; the patient pays only their share.
        return View(PayModel(details, details.Balance.PatientDue, null));
    }

    // POST /patient/invoices/5/pay   -> the payment gateway page
    [HttpPost("{id:long}/pay")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(long id, decimal amount, string? idempotencyKey)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var details = await OwnInvoiceAsync(id, patient.PatientId);
        if (details is null) return NotFound();

        if (!PaymentHelper.SandboxEnabled(_configuration, _environment))
        {
            return View(PayModel(details, amount, "Online payment is not available now. Please pay at the reception."));
        }

        var me = new BillingUser
        {
            UserId = _userManager.GetUserId(User)!,
            UserName = User.Identity?.Name ?? patient.FullName,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        };

        var result = await _paymentFacade.StartOnlineAsync(id, amount, idempotencyKey, me, patient.PatientId);

        if (!result.Success)
        {
            return View(PayModel(details, amount, result.Error));
        }

        return RedirectToAction("Checkout", "SandboxGateway", new { sessionId = result.Payment!.GatewayTxnId, from = "patient" });
    }

    // GET /patient/invoices/receipt/12
    [HttpGet("receipt/{paymentId:long}")]
    public async Task<IActionResult> Receipt(long paymentId)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var payment = await _paymentFacade.GetReceiptAsync(paymentId);

        if (payment is null ||
            payment.Invoice.PatientId != patient.PatientId ||
            payment.Status != PaymentStatus.Successful)
        {
            return NotFound();
        }

        return View("~/Views/Payment/Receipt.cshtml", new ReceiptViewModel
        {
            Payment = payment,
            BackUrl = Url.Action(nameof(Pay), new { id = payment.InvoiceId })!
        });
    }

    // Own, finalized invoice (or null).
    private async Task<InvoiceDetails?> OwnInvoiceAsync(long id, int patientId)
    {
        var details = await _invoiceFacade.GetDetailsAsync(id);

        return details is null || details.Invoice.PatientId != patientId || details.Invoice.FinalizedAt is null
            ? null
            : details;
    }

    private PatientPayViewModel PayModel(InvoiceDetails details, decimal amount, string? error) => new()
    {
        Details = details,
        Amount = amount,
        IdempotencyKey = PaymentHelper.NewKey(),
        SandboxEnabled = PaymentHelper.SandboxEnabled(_configuration, _environment),
        Error = error
    };

    private async Task<Patient?> CurrentPatientAsync()
    {
        var userId = _userManager.GetUserId(User);

        return (await _patientFacade.GetAllAsync())
            .FirstOrDefault(p => p.UserId == userId && p.IsActive);
    }
}
