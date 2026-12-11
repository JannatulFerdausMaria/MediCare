using MediCare.Framework;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Small helpers for the payment screens and the sandbox gateway.
/// </summary>
public static class PaymentHelper
{
    // The sandbox gateway works in Development, or anywhere when "Payments:Sandbox:Enabled" is true.
    // Set it to false to switch it off (e.g. on a live server before a real gateway is added).
    public static bool SandboxEnabled(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var value = configuration[SandboxGateway.EnabledKey];
        return bool.TryParse(value, out var enabled) ? enabled : environment.IsDevelopment();
    }

    // Shared webhook secret (User Secrets / appsettings). Falls back to the development secret.
    public static string WebhookSecret(IConfiguration configuration)
    {
        var secret = configuration[SandboxGateway.SecretKey];
        return string.IsNullOrWhiteSpace(secret) ? SandboxGateway.DevelopmentSecret : secret;
    }

    // One-time key for a payment form (Payment.IdempotencyKey).
    public static string NewKey() => Guid.NewGuid().ToString("N");

    public static string PaymentBadge(string status) => status switch
    {
        PaymentStatus.Successful => "bg-success",
        PaymentStatus.Pending => "bg-warning text-dark",
        PaymentStatus.Failed => "bg-danger",
        PaymentStatus.Cancelled => "bg-secondary",
        _ => "bg-light text-dark"
    };

    public static string RefundBadge(string status) => status switch
    {
        RefundStatus.Requested => "bg-info text-dark",
        RefundStatus.Completed => "bg-success",
        RefundStatus.Rejected => "bg-secondary",
        _ => "bg-light text-dark"
    };

    public static string WebhookBadge(string status) => status switch
    {
        WebhookStatus.Processed => "bg-success",
        WebhookStatus.Ignored => "bg-secondary",
        WebhookStatus.Failed => "bg-danger",
        _ => "bg-warning text-dark"
    };

    public static string MethodIcon(string method) => method switch
    {
        PaymentMethod.Cash => "bi-cash-coin",
        PaymentMethod.Card => "bi-credit-card",
        PaymentMethod.MobileBanking => "bi-phone",
        PaymentMethod.Online => "bi-globe",
        PaymentMethod.Insurance => "bi-shield-check",   // Task 18
        _ => "bi-wallet2"
    };

    // Who did it (name, else email).
    public static string UserName(MediCare.Entities.ApplicationUser? user)
        => user is null ? "" : !string.IsNullOrWhiteSpace(user.FullName) ? user.FullName : user.UserName ?? "";
}
