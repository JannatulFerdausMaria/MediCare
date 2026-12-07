using MediCare.Entities;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Staff payment list (filters, rows and the day's collection summary).
/// </summary>
public class PaymentListViewModel
{
    public DateTime? Date { get; set; }
    public string? Method { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public List<Payment> Items { get; set; } = new();

    // Refunds completed on the chosen day (for the cash summary).
    public List<Refund> RefundsCompleted { get; set; } = new();

    public decimal Received(string method) => Items
        .Where(p => p.Status == PaymentStatus.Successful && p.PaymentMethod == method)
        .Sum(p => p.Amount);

    public decimal RefundedBy(string method) => RefundsCompleted
        .Where(r => r.Payment.PaymentMethod == method)
        .Sum(r => r.RefundAmount);
}

/// <summary>
/// Refund list (approvals).
/// </summary>
public class RefundListViewModel
{
    public string? Status { get; set; }
    public List<Refund> Items { get; set; } = new();
    public string CurrentUserId { get; set; } = string.Empty;
    public bool CanApprove { get; set; }
}

/// <summary>
/// Printable money receipt (staff and patient).
/// </summary>
public class ReceiptViewModel
{
    public Payment Payment { get; set; } = null!;
    public string BackUrl { get; set; } = "/";
}

/// <summary>
/// Patient "Pay online" page.
/// </summary>
public class PatientPayViewModel
{
    public InvoiceDetails Details { get; set; } = null!;
    public decimal Amount { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public bool SandboxEnabled { get; set; }
    public string? Error { get; set; }
}

/// <summary>
/// Sandbox gateway checkout page.
/// </summary>
public class SandboxCheckoutViewModel
{
    public CheckoutInfo Checkout { get; set; } = null!;
    public string From { get; set; } = "staff";
    public string ReturnUrl { get; set; } = "/";
}

/// <summary>
/// Sandbox gateway result page (after Pay / Fail): our webhook answer and a "send again" test button.
/// </summary>
public class SandboxResultViewModel
{
    public SandboxCompletion Completion { get; set; } = null!;
    public bool Paid { get; set; }
    public string ReturnUrl { get; set; } = "/";
    public string WebhookUrl { get; set; } = string.Empty;
}
