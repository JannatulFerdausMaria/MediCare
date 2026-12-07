using MediCare.Entities;

namespace MediCare.Facade.Models;

/// <summary>
/// Result of a payment / refund action. Success = false means nothing was saved and Error says why.
/// </summary>
public class PaymentResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public string? Message { get; private set; }
    public long InvoiceId { get; private set; }
    public Payment? Payment { get; private set; }
    public Refund? Refund { get; private set; }

    public static PaymentResult Ok(long invoiceId, string message, Payment? payment = null, Refund? refund = null)
        => new() { Success = true, InvoiceId = invoiceId, Message = message, Payment = payment, Refund = refund };

    public static PaymentResult Fail(string error, long invoiceId = 0)
        => new() { Success = false, Error = error, InvoiceId = invoiceId };
}

/// <summary>
/// What the webhook endpoint answers to the gateway.
/// StatusCode 200 = "got it, do not send again" (also for duplicates). 400 / 401 = bad request / bad signature.
/// </summary>
public class WebhookResult
{
    public int StatusCode { get; set; } = 200;

    // processed / duplicate / ignored / failed / invalid
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public static WebhookResult Make(int statusCode, string status, string message)
        => new() { StatusCode = statusCode, Status = status, Message = message };
}

/// <summary>
/// The sandbox checkout page: the online payment, its invoice and whether the link has expired.
/// </summary>
public class CheckoutInfo
{
    public Payment Payment { get; set; } = null!;
    public bool Expired { get; set; }
    public DateTime ExpiresAt { get; set; }
}

/// <summary>
/// What the sandbox gateway did after "Pay" / "Fail": the signed webhook it sent and our answer.
/// The page can send the same webhook again to show that it is processed only once.
/// </summary>
public class SandboxCompletion
{
    public bool Sent { get; set; }
    public string? Error { get; set; }
    public string EventBody { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
    public WebhookResult? Answer { get; set; }
    public long InvoiceId { get; set; }
    public int PatientId { get; set; }
}
