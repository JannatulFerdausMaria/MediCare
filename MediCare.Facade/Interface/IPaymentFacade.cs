namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IPaymentFacade
{
    Task<Payment?> GetByIdAsync(long paymentId);
    Task<IEnumerable<Payment>> GetAllAsync();
    Task AddAsync(Payment entity);
    Task UpdateAsync(Payment entity);
    Task DeleteAsync(long paymentId);

    // ---- Payment & Refund (Task 11, FR-47 to FR-50) ----

    // Desk payment (cash / card / mobile banking), full or partial, up to the balance due.
    // idempotencyKey comes from the form: the same form sent twice saves only one payment.
    Task<PaymentResult> RecordDeskPaymentAsync(long invoiceId, decimal amount, string method, string? reference,
                                               string? idempotencyKey, BillingUser user);

    // Starts an online payment (status Pending). The browser then goes to the gateway checkout page.
    // onlyForPatientId: when a patient pays, the invoice must be theirs.
    Task<PaymentResult> StartOnlineAsync(long invoiceId, decimal amount, string? idempotencyKey, BillingUser user,
                                         int? onlyForPatientId);

    // Sandbox gateway pages.
    Task<CheckoutInfo?> GetCheckoutAsync(string sessionId);
    Task<PaymentResult> CancelCheckoutAsync(string sessionId);

    // The sandbox gateway finishes the checkout (paid or failed) and sends the signed webhook.
    Task<SandboxCompletion> CompleteSandboxCheckoutAsync(string sessionId, bool paid, string webhookSecret);

    // Webhook from the gateway. Checks the signature, saves the event once (unique EventId), then applies it.
    // The same event sent again answers "duplicate" and changes nothing.
    Task<WebhookResult> HandleSandboxWebhookAsync(string rawBody, string? signature, string webhookSecret);

    // Refunds (FR-50): the desk asks, a Branch Manager / Admin (not the same person) approves or rejects.
    Task<PaymentResult> RequestRefundAsync(long paymentId, decimal amount, string? reason, BillingUser user);
    Task<PaymentResult> ApproveRefundAsync(long refundId, string? note, BillingUser user);
    Task<PaymentResult> RejectRefundAsync(long refundId, string? reason, BillingUser user);

    // Read-only screens.
    Task<Payment?> GetReceiptAsync(long paymentId);
    Task<List<Payment>> SearchAsync(DateTime? date, string? method, string? status, string? text);
    Task<List<Refund>> GetRefundsAsync(DateTime? date, string? status);
    Task<List<WebhookEvent>> GetGatewayLogAsync(int count);
}
