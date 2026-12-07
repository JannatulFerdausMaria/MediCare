using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// The fake payment gateway's own website (sandbox). In real life the patient is sent to SSLCommerz / bKash here.
/// No real money and no card data is saved. "Pay" makes the gateway send a signed webhook to MediCare
/// (server to server); only that webhook marks the payment as paid.
/// URL: /sandbox-pay/{sessionId}
/// No login: like a real gateway page, it is opened by its long random session id.
/// Works in Development, or when "Payments:Sandbox:Enabled" is true.
/// </summary>
[AllowAnonymous]
[Route(UrlRewrite.GatewayUrl.SandboxCheckout)]
public class SandboxGatewayController : Controller
{
    private readonly IPaymentFacade _paymentFacade;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public SandboxGatewayController(IPaymentFacade paymentFacade, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _paymentFacade = paymentFacade;
        _configuration = configuration;
        _environment = environment;
    }

    // GET /sandbox-pay/SBX-CS-xxxx?from=patient
    [HttpGet("{sessionId}")]
    public async Task<IActionResult> Checkout(string sessionId, string? from)
    {
        if (!Enabled()) return NotFound();

        var checkout = await _paymentFacade.GetCheckoutAsync(sessionId);
        if (checkout is null) return NotFound();

        return View(new SandboxCheckoutViewModel
        {
            Checkout = checkout,
            From = CleanFrom(from),
            ReturnUrl = ReturnUrl(CleanFrom(from), checkout.Payment.InvoiceId)
        });
    }

    // POST /sandbox-pay/SBX-CS-xxxx/pay   (paid = true: success, false: card declined)
    [HttpPost("{sessionId}/pay")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(string sessionId, bool paid, string? from)
    {
        if (!Enabled()) return NotFound();

        var completion = await _paymentFacade.CompleteSandboxCheckoutAsync(sessionId, paid, PaymentHelper.WebhookSecret(_configuration));

        return View("Result", new SandboxResultViewModel
        {
            Completion = completion,
            Paid = paid,
            ReturnUrl = ReturnUrl(CleanFrom(from), completion.InvoiceId),
            WebhookUrl = "/" + UrlRewrite.GatewayUrl.SandboxWebhook
        });
    }

    // POST /sandbox-pay/SBX-CS-xxxx/cancel   (patient pressed "Cancel and go back")
    [HttpPost("{sessionId}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string sessionId, string? from)
    {
        if (!Enabled()) return NotFound();

        var result = await _paymentFacade.CancelCheckoutAsync(sessionId);

        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return Redirect(ReturnUrl(CleanFrom(from), result.InvoiceId));
    }

    private bool Enabled() => PaymentHelper.SandboxEnabled(_configuration, _environment);

    private static string CleanFrom(string? from) => from == "patient" ? "patient" : "staff";

    // Back to MediCare: the patient's invoice list, or the staff invoice screen. Only these two local pages.
    private string ReturnUrl(string from, long invoiceId)
    {
        if (from == "patient")
        {
            return invoiceId > 0
                ? Url.Action("Pay", "PatientInvoice", new { id = invoiceId })!
                : Url.Action("Index", "PatientInvoice")!;
        }

        return invoiceId > 0
            ? Url.Action("Details", "Invoice", new { id = invoiceId })!
            : Url.Action("Index", "Payment")!;
    }
}
