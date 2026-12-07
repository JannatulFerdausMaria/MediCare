using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Webhook from the payment gateway (server to server, FR-49).
/// POST /api/payments/webhook/sandbox  with header X-Sandbox-Signature: sha256=&lt;HMAC of the body&gt;
/// No login and no anti-forgery token (the gateway cannot have one); the HMAC signature proves it is the gateway.
/// Idempotent: the same event id is saved and applied only once. A repeat answers 200 "duplicate".
/// </summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[ApiController]
public class PaymentWebhookController : ControllerBase
{
    private const int MaxBodyBytes = 64 * 1024;

    private readonly IPaymentFacade _paymentFacade;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public PaymentWebhookController(IPaymentFacade paymentFacade, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _paymentFacade = paymentFacade;
        _configuration = configuration;
        _environment = environment;
    }

    [HttpPost(UrlRewrite.GatewayUrl.SandboxWebhook)]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> Sandbox()
    {
        if (!PaymentHelper.SandboxEnabled(_configuration, _environment)) return NotFound();

        // The signature is made from the exact bytes sent, so read the raw body (no model binding).
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();

        var result = await _paymentFacade.HandleSandboxWebhookAsync(
            body,
            Request.Headers[SandboxGateway.SignatureHeader].FirstOrDefault(),
            PaymentHelper.WebhookSecret(_configuration));

        return StatusCode(result.StatusCode, new { status = result.Status, message = result.Message });
    }
}
