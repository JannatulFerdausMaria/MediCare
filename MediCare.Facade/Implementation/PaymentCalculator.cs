using System.Security.Cryptography;
using System.Text;
using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Small money helpers for payments and refunds (used by the facade and the screens).
/// </summary>
public static class PaymentCalculator
{
    // Refund amounts already used on a payment: completed ones and ones still waiting for approval.
    public static decimal RefundHeld(Payment payment)
        => payment.Refunds
            .Where(r => r.Status == RefundStatus.Completed || r.Status == RefundStatus.Requested)
            .Sum(r => r.RefundAmount);

    public static decimal RefundCompleted(Payment payment)
        => payment.Refunds.Where(r => r.Status == RefundStatus.Completed).Sum(r => r.RefundAmount);

    // How much of this payment can still be refunded. Insurance claim money (Task 18) is never refunded here.
    public static decimal Refundable(Payment payment)
        => payment.Status == PaymentStatus.Successful && payment.PaymentMethod != PaymentMethod.Insurance
            ? Math.Max(0, payment.Amount - RefundHeld(payment))
            : 0;

    // An online checkout that was not finished in time.
    // expiryMinutes: the "Online checkout expiry" setting (Task 15). Not given = the built-in default.
    public static bool IsExpired(Payment payment, DateTime now, int? expiryMinutes = null)
        => payment.Status == PaymentStatus.Pending &&
           payment.PaymentMethod == PaymentMethod.Online &&
           payment.CreatedAt.AddMinutes(expiryMinutes ?? PaymentRules.CheckoutExpiryMinutes) < now;
}

/// <summary>
/// The fake payment gateway (sandbox). In real life this is the provider's server (SSLCommerz, bKash ...).
/// It makes checkout session ids and refund ids, and signs webhooks with HMAC-SHA256 like a real gateway.
/// </summary>
public static class SandboxGatewayClient
{
    public static string NewSessionId() => SandboxGateway.SessionPrefix + Guid.NewGuid().ToString("N");

    // "Calls the gateway refund API". The sandbox always accepts and returns a refund id.
    public static string Refund(string sessionId, decimal amount) => SandboxGateway.RefundPrefix + Guid.NewGuid().ToString("N");

    // Hex HMAC-SHA256 of the raw body with the shared secret.
    public static string Sign(string body, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return "sha256=" + Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
    }

    // Constant-time compare, so the signature cannot be guessed byte by byte.
    public static bool Verify(string body, string? signature, string secret)
    {
        if (string.IsNullOrWhiteSpace(signature)) return false;

        var expected = Encoding.UTF8.GetBytes(Sign(body, secret));
        var actual = Encoding.UTF8.GetBytes(signature.Trim());

        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
