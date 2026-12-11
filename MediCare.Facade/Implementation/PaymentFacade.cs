using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Payment &amp; Refund engine (FR-47 to FR-50, BR-19).
/// Rules:
///  - Only a finalized invoice (Unpaid / Partially paid) can be paid. Full or partial, never more than the balance due.
///  - Desk payment (cash / card / mobile banking) is Successful at once. Card and mobile need a reference number,
///    and the same reference cannot be used twice.
///  - Online payment: Pending -> the sandbox gateway -> the gateway's signed webhook makes it Successful / Failed.
///    The screen never marks an online payment as paid; only the verified webhook does.
///  - Idempotency (no double charge):
///      * every payment form carries a one-time key (Payment.IdempotencyKey): the same form sent twice = one payment;
///      * every webhook event is saved once (WebhookEvent unique ProviderName + EventId): a repeated event = "duplicate";
///      * a payment that is no longer Pending is never changed by a webhook again.
///  - Every money change locks the invoice row first (UPDLOCK), so two payments / refunds of one invoice never overlap.
///  - Invoice status follows the balance: Unpaid -> Partially paid -> Paid (and back when a refund is completed).
///  - Refund: the desk asks (amount + reason), a Branch Manager / Admin who did not ask approves or rejects.
///    The asked amount is held, so the same money cannot be refunded twice. Online payments are refunded through
///    the gateway (refund id saved). Every step goes to AuditLog and shows in the invoice History.
/// </summary>
public class PaymentFacade : IPaymentFacade
{
    private const string GatewayUserName = "Payment gateway";

    private readonly IPaymentRepository _repository;
    private readonly IInvoiceRepository _invoices;
    private readonly IWebhookEventRepository _webhooks;
    private readonly ISystemSettingFacade _settings;

    public PaymentFacade(IPaymentRepository repository, IInvoiceRepository invoices, IWebhookEventRepository webhooks,
                         ISystemSettingFacade settings)
    {
        _repository = repository;
        _invoices = invoices;
        _webhooks = webhooks;
        _settings = settings;
    }

    // Task 15: "Online checkout expiry" setting (minutes).
    private Task<int> GetCheckoutExpiryMinutesAsync() => _settings.GetIntAsync(SettingKeys.PaymentCheckoutExpiryMinutes);

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<Payment?> GetByIdAsync(long paymentId) => _repository.GetByIdAsync(paymentId);
    public Task<IEnumerable<Payment>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(Payment entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(Payment entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long paymentId) => _repository.DeleteAsync(paymentId);

    // ---------------- Desk payment (FR-47) ----------------

    public async Task<PaymentResult> RecordDeskPaymentAsync(long invoiceId, decimal amount, string method, string? reference,
                                                            string? idempotencyKey, BillingUser user)
    {
        if (!PaymentMethod.Desk.Contains(method))
        {
            return PaymentResult.Fail("Choose cash, card or mobile banking.", invoiceId);
        }

        reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();

        if (PaymentMethod.NeedsReference(method) && reference is null)
        {
            return PaymentResult.Fail(method == PaymentMethod.Card
                ? "Write the POS slip / approval number for a card payment."
                : "Write the mobile banking transaction ID (TrxID).", invoiceId);
        }

        if (reference is { Length: > PaymentRules.MaxReferenceLength })
        {
            return PaymentResult.Fail($"Reference can be at most {PaymentRules.MaxReferenceLength} characters.", invoiceId);
        }

        var keyError = CheckKey(idempotencyKey);
        if (keyError is not null) return PaymentResult.Fail(keyError, invoiceId);

        amount = BillingCalculator.Money(amount);

        return await SafeAsync(invoiceId, () => _invoices.RunInTransactionAsync(async () =>
        {
            var invoice = await _invoices.LockForUpdateAsync(invoiceId);

            if (invoice is null)
            {
                return PaymentResult.Fail("Invoice not found.", invoiceId);
            }

            // Same form sent again (double click, refresh, network retry): return the first payment, save nothing.
            var same = invoice.Payments.FirstOrDefault(p => p.IdempotencyKey == idempotencyKey);

            if (same is not null)
            {
                return PaymentResult.Ok(invoiceId,
                    $"This payment was already saved ({PaymentRules.ReceiptNo(same.PaymentId)}). Nothing was charged twice.", same);
            }

            var error = CheckPayable(invoice, amount);
            if (error is not null) return PaymentResult.Fail(error, invoiceId);

            if (reference is not null && PaymentMethod.NeedsReference(method) &&
                await _repository.ReferenceUsedAsync(method, reference))
            {
                return PaymentResult.Fail($"Reference '{reference}' was already used for another {PaymentMethod.Label(method).ToLower()} payment. Check the slip.", invoiceId);
            }

            var now = DateTime.Now;
            var payment = new Payment
            {
                InvoiceId = invoice.InvoiceId,
                Amount = amount,
                Currency = PaymentRules.Currency,
                PaymentMethod = method,
                GatewayTxnId = reference,
                IdempotencyKey = idempotencyKey,
                Status = PaymentStatus.Successful,
                PaidAt = now,
                VerifiedAt = now,
                CreatedAt = now
            };

            invoice.Payments.Add(payment);
            RefreshInvoiceStatus(invoice);
            await _invoices.SaveAsync();

            Audit(invoice, PaymentAudit.Received, user.UserId, user.UserName, user.IpAddress, new
            {
                payment.PaymentId,
                ReceiptNo = PaymentRules.ReceiptNo(payment.PaymentId),
                payment.Amount,
                Method = method,
                Reference = reference,
                NewStatus = invoice.Status
            });
            await _invoices.SaveAsync();

            var due = BillingCalculator.Balance(invoice).Outstanding;

            return PaymentResult.Ok(invoiceId,
                $"{PaymentMethod.Label(method)} payment of {amount:0.00} received ({PaymentRules.ReceiptNo(payment.PaymentId)}). " +
                (due > 0 ? $"Balance due {due:0.00}." : "Invoice fully paid."), payment);
        }));
    }

    // ---------------- Online payment (FR-48) ----------------

    public async Task<PaymentResult> StartOnlineAsync(long invoiceId, decimal amount, string? idempotencyKey, BillingUser user,
                                                      int? onlyForPatientId)
    {
        var keyError = CheckKey(idempotencyKey);
        if (keyError is not null) return PaymentResult.Fail(keyError, invoiceId);

        amount = BillingCalculator.Money(amount);
        var expiryMinutes = await GetCheckoutExpiryMinutesAsync();

        return await SafeAsync(invoiceId, () => _invoices.RunInTransactionAsync(async () =>
        {
            var invoice = await _invoices.LockForUpdateAsync(invoiceId);

            if (invoice is null || (onlyForPatientId.HasValue && invoice.PatientId != onlyForPatientId.Value))
            {
                return PaymentResult.Fail("Invoice not found.", invoiceId);
            }

            var now = DateTime.Now;

            // Same "Pay online" form sent twice: go to the same checkout, do not start a second one.
            var same = invoice.Payments.FirstOrDefault(p => p.IdempotencyKey == idempotencyKey);

            if (same is not null)
            {
                return same.Status == PaymentStatus.Pending && !PaymentCalculator.IsExpired(same, now, expiryMinutes)
                    ? PaymentResult.Ok(invoiceId, "Continue the payment on the gateway page.", same)
                    : PaymentResult.Fail($"This payment form was already used (payment {same.Status.ToLower()}). Open the invoice again.", invoiceId);
            }

            // Old checkouts that were never finished are closed, so they cannot be paid any more.
            foreach (var old in invoice.Payments.Where(p => PaymentCalculator.IsExpired(p, now, expiryMinutes)).ToList())
            {
                old.Status = PaymentStatus.Cancelled;
                Audit(invoice, PaymentAudit.OnlineCancelled, null, GatewayUserName, null, new
                {
                    old.PaymentId,
                    old.Amount,
                    Reason = $"Checkout not finished in {expiryMinutes} minutes"
                });
            }

            var error = CheckPayable(invoice, amount);
            if (error is not null) return PaymentResult.Fail(error, invoiceId);

            var payment = new Payment
            {
                InvoiceId = invoice.InvoiceId,
                Amount = amount,
                Currency = PaymentRules.Currency,
                PaymentMethod = PaymentMethod.Online,
                GatewayName = SandboxGateway.ProviderName,
                GatewayTxnId = SandboxGatewayClient.NewSessionId(),
                IdempotencyKey = idempotencyKey,
                Status = PaymentStatus.Pending,
                CreatedAt = now
            };

            invoice.Payments.Add(payment);
            await _invoices.SaveAsync();

            Audit(invoice, PaymentAudit.OnlineStarted, user.UserId, user.UserName, user.IpAddress, new
            {
                payment.PaymentId,
                payment.Amount,
                Method = PaymentMethod.Online,
                Reference = payment.GatewayTxnId
            });
            await _invoices.SaveAsync();

            return PaymentResult.Ok(invoiceId, "Opening the payment gateway.", payment);
        }));
    }

    public async Task<CheckoutInfo?> GetCheckoutAsync(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) return null;

        var payment = await _repository.GetByGatewayTxnAsync(SandboxGateway.ProviderName, sessionId);

        if (payment is null || payment.PaymentMethod != PaymentMethod.Online) return null;

        var expiryMinutes = await GetCheckoutExpiryMinutesAsync();

        return new CheckoutInfo
        {
            Payment = payment,
            ExpiresAt = payment.CreatedAt.AddMinutes(expiryMinutes),
            Expired = PaymentCalculator.IsExpired(payment, DateTime.Now, expiryMinutes)
        };
    }

    public async Task<PaymentResult> CancelCheckoutAsync(string sessionId)
    {
        var invoiceId = await _repository.FindInvoiceIdByGatewayTxnAsync(SandboxGateway.ProviderName, sessionId ?? "");

        if (invoiceId is null) return PaymentResult.Fail("Payment not found.");

        return await SafeAsync(invoiceId.Value, () => _invoices.RunInTransactionAsync(async () =>
        {
            var invoice = await _invoices.LockForUpdateAsync(invoiceId.Value);
            var payment = invoice?.Payments.FirstOrDefault(p => p.GatewayTxnId == sessionId && p.GatewayName == SandboxGateway.ProviderName);

            if (invoice is null || payment is null)
            {
                return PaymentResult.Fail("Payment not found.");
            }

            if (payment.Status != PaymentStatus.Pending)
            {
                return PaymentResult.Ok(invoice.InvoiceId, $"This payment is already {payment.Status.ToLower()}.", payment);
            }

            payment.Status = PaymentStatus.Cancelled;

            Audit(invoice, PaymentAudit.OnlineCancelled, null, GatewayUserName, null, new
            {
                payment.PaymentId,
                payment.Amount,
                Reason = "Patient cancelled on the payment page"
            });
            await _invoices.SaveAsync();

            return PaymentResult.Ok(invoice.InvoiceId, "Online payment cancelled. No money was taken.", payment);
        }));
    }

    public async Task<SandboxCompletion> CompleteSandboxCheckoutAsync(string sessionId, bool paid, string webhookSecret)
    {
        var checkout = await GetCheckoutAsync(sessionId);

        if (checkout is null)
        {
            return new SandboxCompletion { Error = "Payment not found." };
        }

        var payment = checkout.Payment;
        var completion = new SandboxCompletion
        {
            InvoiceId = payment.InvoiceId,
            PatientId = payment.Invoice.PatientId
        };

        if (payment.Status == PaymentStatus.Pending && checkout.Expired)
        {
            completion.Error = "This payment link has expired. Start the payment again from the invoice.";
            return completion;
        }

        if (payment.Status is PaymentStatus.Cancelled)
        {
            completion.Error = "This payment was cancelled. Start the payment again from the invoice.";
            return completion;
        }

        // The gateway sends one event per result. Its id never changes, so a repeat is a duplicate.
        var type = paid ? GatewayEventType.PaymentSucceeded : GatewayEventType.PaymentFailed;
        var body = new JsonObject
        {
            ["id"] = $"evt_{sessionId}_{(paid ? "succeeded" : "failed")}",
            ["type"] = type,
            ["created"] = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"),
            ["data"] = new JsonObject
            {
                ["session_id"] = sessionId,
                ["amount"] = payment.Amount,
                ["currency"] = payment.Currency,
                ["card_last4"] = paid ? "4242" : "0002"
            }
        }.ToJsonString();

        completion.EventBody = body;
        completion.Signature = SandboxGatewayClient.Sign(body, webhookSecret);

        // Server-to-server call to our webhook (same code path as POST /api/payments/webhook/sandbox).
        completion.Answer = await HandleSandboxWebhookAsync(body, completion.Signature, webhookSecret);
        completion.Sent = true;

        return completion;
    }

    // ---------------- Webhook (FR-49, idempotent) ----------------

    public async Task<WebhookResult> HandleSandboxWebhookAsync(string rawBody, string? signature, string webhookSecret)
    {
        if (!SandboxGatewayClient.Verify(rawBody ?? "", signature, webhookSecret))
        {
            return WebhookResult.Make(401, "invalid", "Signature check failed. Event not saved.");
        }

        string eventId, eventType, sessionId, currency;
        decimal amount;

        try
        {
            using var doc = JsonDocument.Parse(rawBody!);
            var root = doc.RootElement;
            var data = root.GetProperty("data");

            eventId = root.GetProperty("id").GetString() ?? "";
            eventType = root.GetProperty("type").GetString() ?? "";
            sessionId = data.GetProperty("session_id").GetString() ?? "";
            currency = data.GetProperty("currency").GetString() ?? "";
            amount = data.GetProperty("amount").GetDecimal();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return WebhookResult.Make(400, "invalid", "Body is not a valid gateway event.");
        }

        if (eventId.Length is 0 or > 200 || eventType.Length is 0 or > 100)
        {
            return WebhookResult.Make(400, "invalid", "Event id or type is missing.");
        }

        // Fast path: already saved -> do nothing.
        var seen = await _webhooks.FindAsync(SandboxGateway.ProviderName, eventId);
        if (seen is not null) return Duplicate(seen);

        var invoiceId = await _repository.FindInvoiceIdByGatewayTxnAsync(SandboxGateway.ProviderName, sessionId);

        try
        {
            return await _invoices.RunInTransactionAsync(async () =>
            {
                // Lock the invoice first, then check again: a second copy of the event that arrived at the
                // same moment waits here and then finds the saved row.
                var invoice = invoiceId.HasValue ? await _invoices.LockForUpdateAsync(invoiceId.Value) : null;

                var again = await _webhooks.FindAsync(SandboxGateway.ProviderName, eventId);
                if (again is not null) return Duplicate(again);

                var now = DateTime.Now;
                var row = new WebhookEvent
                {
                    ProviderName = SandboxGateway.ProviderName,
                    EventId = eventId,
                    EventType = eventType,
                    Payload = rawBody!,
                    ProcessingStatus = WebhookStatus.Received,
                    ReceivedAt = now
                };

                _webhooks.Add(row);
                await _invoices.SaveAsync();   // UNIQUE (ProviderName, EventId): a copy can never be saved twice

                var (status, message) = Apply(invoice, sessionId, eventType, amount, currency, now);

                row.ProcessingStatus = status;
                row.ProcessedAt = DateTime.Now;
                await _invoices.SaveAsync();

                return WebhookResult.Make(200, status.ToLower(), message);
            });
        }
        catch (DbUpdateException)
        {
            // The unique index stopped a second copy that was saved at the same moment.
            var saved = await _webhooks.FindAsync(SandboxGateway.ProviderName, eventId);
            if (saved is not null) return Duplicate(saved);

            return WebhookResult.Make(500, "error", "Could not save the event. The gateway will send it again.");
        }
    }

    // Applies one new event to its payment. Returns the WebhookEvent.ProcessingStatus and a message.
    private (string Status, string Message) Apply(Invoice? invoice, string sessionId, string eventType,
                                                  decimal amount, string currency, DateTime now)
    {
        var payment = invoice?.Payments.FirstOrDefault(p => p.GatewayName == SandboxGateway.ProviderName && p.GatewayTxnId == sessionId);

        if (invoice is null || payment is null)
        {
            return (WebhookStatus.Failed, $"No payment with session {sessionId}.");
        }

        if (eventType != GatewayEventType.PaymentSucceeded && eventType != GatewayEventType.PaymentFailed)
        {
            return (WebhookStatus.Ignored, $"Event type {eventType} is not used.");
        }

        // A payment is final once it is not Pending. Any later event for it changes nothing.
        if (payment.Status != PaymentStatus.Pending)
        {
            return (WebhookStatus.Ignored, $"Payment {PaymentRules.ReceiptNo(payment.PaymentId)} is already {payment.Status.ToLower()}. Nothing changed.");
        }

        if (eventType == GatewayEventType.PaymentFailed)
        {
            payment.Status = PaymentStatus.Failed;
            payment.VerifiedAt = now;

            Audit(invoice, PaymentAudit.OnlineFailed, null, GatewayUserName, null, new
            {
                payment.PaymentId,
                payment.Amount,
                Reference = sessionId,
                Reason = "Declined by the gateway"
            });

            return (WebhookStatus.Processed, "Payment marked as failed. No money was taken.");
        }

        if (BillingCalculator.Money(amount) != payment.Amount || !string.Equals(currency, payment.Currency, StringComparison.OrdinalIgnoreCase))
        {
            // Do not trust a different amount. The payment stays Pending for a person to check.
            return (WebhookStatus.Failed, $"Amount {amount:0.00} {currency} does not match the payment ({payment.Amount:0.00} {payment.Currency}).");
        }

        payment.Status = PaymentStatus.Successful;
        payment.PaidAt = now;
        payment.VerifiedAt = now;

        var oldStatus = invoice.Status;
        RefreshInvoiceStatus(invoice);

        var balance = BillingCalculator.Balance(invoice);

        Audit(invoice, PaymentAudit.OnlineSucceeded, null, GatewayUserName, null, new
        {
            payment.PaymentId,
            ReceiptNo = PaymentRules.ReceiptNo(payment.PaymentId),
            payment.Amount,
            Method = PaymentMethod.Online,
            Reference = sessionId,
            NewStatus = invoice.Status,
            Note = oldStatus == InvoiceStatus.Cancelled
                ? "Invoice was cancelled before this payment finished: refund it."
                : balance.Overpaid > 0 ? $"Paid {balance.Overpaid:0.00} more than the total: refund the extra." : null
        });

        return (WebhookStatus.Processed, $"Payment {PaymentRules.ReceiptNo(payment.PaymentId)} of {payment.Amount:0.00} confirmed.");
    }

    private static WebhookResult Duplicate(WebhookEvent saved)
        => WebhookResult.Make(200, "duplicate",
            $"Event {saved.EventId} was already received at {saved.ReceivedAt:dd MMM yyyy hh:mm:ss tt} ({saved.ProcessingStatus}). Nothing changed.");

    // ---------------- Refund (FR-50) ----------------

    public async Task<PaymentResult> RequestRefundAsync(long paymentId, decimal amount, string? reason, BillingUser user)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        var reasonError = CheckReason(reason, "the refund");
        if (reasonError is not null) return PaymentResult.Fail(reasonError);

        amount = BillingCalculator.Money(amount);

        if (amount <= 0)
        {
            return PaymentResult.Fail("Refund amount must be more than 0.");
        }

        var found = await _repository.GetReceiptAsync(paymentId);
        if (found is null) return PaymentResult.Fail("Payment not found.");

        var invoiceId = found.InvoiceId;

        return await SafeAsync(invoiceId, () => _invoices.RunInTransactionAsync(async () =>
        {
            var invoice = await _invoices.LockForUpdateAsync(invoiceId);
            var payment = invoice?.Payments.FirstOrDefault(p => p.PaymentId == paymentId);

            if (invoice is null || payment is null)
            {
                return PaymentResult.Fail("Payment not found.", invoiceId);
            }

            if (payment.Status != PaymentStatus.Successful)
            {
                return PaymentResult.Fail("Only a successful payment can be refunded.", invoiceId);
            }

            // Task 18: insurer money is settled with the insurance company, not refunded at the desk.
            if (payment.PaymentMethod == PaymentMethod.Insurance)
            {
                return PaymentResult.Fail("An insurance claim payment cannot be refunded here. Settle it with the insurance company.", invoiceId);
            }

            var refundable = PaymentCalculator.Refundable(payment);

            if (amount > refundable)
            {
                return PaymentResult.Fail(refundable <= 0
                    ? $"Nothing left to refund on {PaymentRules.ReceiptNo(payment.PaymentId)} (refunded or waiting for approval)."
                    : $"You can refund at most {refundable:0.00} from {PaymentRules.ReceiptNo(payment.PaymentId)}.", invoiceId);
            }

            var refund = new Refund
            {
                PaymentId = payment.PaymentId,
                RefundAmount = amount,
                Reason = Cut(reason!, 500),
                Status = RefundStatus.Requested,
                RequestedByUserId = user.UserId,
                RequestedAt = DateTime.Now
            };

            payment.Refunds.Add(refund);
            await _invoices.SaveAsync();

            Audit(invoice, PaymentAudit.RefundRequested, user.UserId, user.UserName, user.IpAddress, new
            {
                refund.RefundId,
                payment.PaymentId,
                ReceiptNo = PaymentRules.ReceiptNo(payment.PaymentId),
                Amount = amount,
                Reason = reason
            });
            await _invoices.SaveAsync();

            return PaymentResult.Ok(invoiceId,
                $"Refund of {amount:0.00} asked. A Branch Manager / Admin (not you) must approve it before the money is given back.",
                payment, refund);
        }));
    }

    public async Task<PaymentResult> ApproveRefundAsync(long refundId, string? note, BillingUser user)
    {
        if (!user.IsApprover)
        {
            return PaymentResult.Fail("Only a Branch Manager or Admin can approve a refund.");
        }

        note = string.IsNullOrWhiteSpace(note) ? null : Cut(note.Trim(), PaymentRules.MaxReasonLength);

        var found = await _repository.GetRefundAsync(refundId);
        if (found is null) return PaymentResult.Fail("Refund not found.");

        var invoiceId = found.Payment.InvoiceId;

        return await SafeAsync(invoiceId, () => _invoices.RunInTransactionAsync(async () =>
        {
            var invoice = await _invoices.LockForUpdateAsync(invoiceId);
            var payment = invoice?.Payments.FirstOrDefault(p => p.PaymentId == found.PaymentId);
            var refund = payment?.Refunds.FirstOrDefault(r => r.RefundId == refundId);

            if (invoice is null || payment is null || refund is null)
            {
                return PaymentResult.Fail("Refund not found.", invoiceId);
            }

            if (refund.Status != RefundStatus.Requested)
            {
                return PaymentResult.Fail($"This refund is already {refund.Status.ToLower()}.", invoiceId);
            }

            if (refund.RequestedByUserId == user.UserId)
            {
                return PaymentResult.Fail("You asked for this refund, so another Branch Manager / Admin must approve it.", invoiceId);
            }

            // Safety check: completed refunds + this one can never be more than the payment.
            if (PaymentCalculator.RefundCompleted(payment) + refund.RefundAmount > payment.Amount)
            {
                return PaymentResult.Fail("This refund is more than what is left on the payment. Reject it.", invoiceId);
            }

            string howToPay;

            if (payment.PaymentMethod == PaymentMethod.Online)
            {
                refund.GatewayRefundId = SandboxGatewayClient.Refund(payment.GatewayTxnId ?? "", refund.RefundAmount);
                howToPay = $"Sent back through the gateway (refund id {refund.GatewayRefundId}).";
            }
            else if (payment.PaymentMethod == PaymentMethod.Cash)
            {
                howToPay = $"Give {refund.RefundAmount:0.00} back to the patient in cash.";
            }
            else
            {
                howToPay = $"Send {refund.RefundAmount:0.00} back to the patient's {PaymentMethod.Label(payment.PaymentMethod).ToLower()} account and keep the slip.";
            }

            refund.Status = RefundStatus.Completed;
            refund.ApprovedByUserId = user.UserId;
            refund.ApprovedAt = DateTime.Now;

            RefreshInvoiceStatus(invoice);

            Audit(invoice, PaymentAudit.RefundCompleted, user.UserId, user.UserName, user.IpAddress, new
            {
                refund.RefundId,
                payment.PaymentId,
                ReceiptNo = PaymentRules.ReceiptNo(payment.PaymentId),
                Amount = refund.RefundAmount,
                Reference = refund.GatewayRefundId,
                Note = note,
                NewStatus = invoice.Status
            });
            await _invoices.SaveAsync();

            return PaymentResult.Ok(invoiceId, $"Refund of {refund.RefundAmount:0.00} approved. {howToPay}", payment, refund);
        }));
    }

    public async Task<PaymentResult> RejectRefundAsync(long refundId, string? reason, BillingUser user)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        var found = await _repository.GetRefundAsync(refundId);
        if (found is null) return PaymentResult.Fail("Refund not found.");

        var invoiceId = found.Payment.InvoiceId;
        var withdraw = found.RequestedByUserId == user.UserId;

        if (!withdraw)
        {
            if (!user.IsApprover)
            {
                return PaymentResult.Fail("Only a Branch Manager or Admin can reject a refund.", invoiceId);
            }

            var reasonError = CheckReason(reason, "rejecting");
            if (reasonError is not null) return PaymentResult.Fail(reasonError, invoiceId);
        }

        return await SafeAsync(invoiceId, () => _invoices.RunInTransactionAsync(async () =>
        {
            var invoice = await _invoices.LockForUpdateAsync(invoiceId);
            var refund = invoice?.Payments.SelectMany(p => p.Refunds).FirstOrDefault(r => r.RefundId == refundId);

            if (invoice is null || refund is null)
            {
                return PaymentResult.Fail("Refund not found.", invoiceId);
            }

            if (refund.Status != RefundStatus.Requested)
            {
                return PaymentResult.Fail($"This refund is already {refund.Status.ToLower()}.", invoiceId);
            }

            // ApprovedBy / ApprovedAt = who decided and when (also for a rejection).
            refund.Status = RefundStatus.Rejected;
            refund.ApprovedByUserId = user.UserId;
            refund.ApprovedAt = DateTime.Now;

            Audit(invoice, PaymentAudit.RefundRejected, user.UserId, user.UserName, user.IpAddress, new
            {
                refund.RefundId,
                refund.PaymentId,
                ReceiptNo = PaymentRules.ReceiptNo(refund.PaymentId),
                Amount = refund.RefundAmount,
                Reason = reason ?? (withdraw ? "Withdrawn by the requester" : null),
                Withdrawn = withdraw
            });
            await _invoices.SaveAsync();

            return PaymentResult.Ok(invoiceId, withdraw ? "Refund request withdrawn." : "Refund rejected.", null, refund);
        }));
    }

    // ---------------- Read-only ----------------

    public Task<Payment?> GetReceiptAsync(long paymentId) => _repository.GetReceiptAsync(paymentId);

    public Task<List<Payment>> SearchAsync(DateTime? date, string? method, string? status, string? text)
        => _repository.SearchAsync(date, method, status, text);

    public Task<List<Refund>> GetRefundsAsync(DateTime? date, string? status) => _repository.GetRefundsAsync(date, status);

    public Task<List<WebhookEvent>> GetGatewayLogAsync(int count) => _webhooks.GetRecentAsync(count);

    // ---------------- Helpers ----------------

    // Can this invoice take this amount now? null = yes.
    private static string? CheckPayable(Invoice invoice, decimal amount)
    {
        if (invoice.Status == InvoiceStatus.Cancelled)
        {
            return "This invoice is cancelled. It cannot be paid.";
        }

        if (!InvoiceStatus.IsFinalized(invoice.Status))
        {
            return "Finalize the invoice before taking payment.";
        }

        var balance = BillingCalculator.Balance(invoice);

        if (balance.Outstanding <= 0)
        {
            return "This invoice is already fully paid.";
        }

        // Task 18: an open insurance claim holds its amount. The patient / desk pays only the rest.
        var due = balance.PatientDue;

        if (due <= 0)
        {
            return $"The rest ({balance.InsuranceHeld:0.00}) is waiting for the insurance claim. Nothing is due from the patient now.";
        }

        if (amount <= 0)
        {
            return "Amount must be more than 0.";
        }

        if (amount > due)
        {
            return balance.InsuranceHeld > 0
                ? $"Amount ({amount:0.00}) is more than the patient's share ({due:0.00}). {balance.InsuranceHeld:0.00} is waiting for the insurance claim."
                : $"Amount ({amount:0.00}) is more than the balance due ({due:0.00}).";
        }

        if (amount < PaymentRules.MinAmount && amount != due)
        {
            return $"Smallest payment is {PaymentRules.MinAmount:0.00} (or the full balance).";
        }

        return null;
    }

    // Finalized invoices follow the balance. Draft / waiting / cancelled ones keep their status.
    private static void RefreshInvoiceStatus(Invoice invoice)
    {
        if (!InvoiceStatus.IsFinalized(invoice.Status)) return;

        var balance = BillingCalculator.Balance(invoice);
        invoice.Status = BillingCalculator.PaymentStatusFor(balance.Total, balance.Paid, balance.Refunded);
    }

    private static string? CheckKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length < 8 || key.Length > 100 ||
            !key.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
        {
            return "The form has expired. Open the invoice again and retry.";
        }

        return null;
    }

    private static string? CheckReason(string? reason, string forWhat)
    {
        if (reason is null || reason.Length < PaymentRules.MinReasonLength || reason.Length > PaymentRules.MaxReasonLength)
        {
            return $"Write a reason for {forWhat} ({PaymentRules.MinReasonLength} to {PaymentRules.MaxReasonLength} characters).";
        }

        return null;
    }

    // Append-only audit row against the invoice, so it shows in the invoice History box.
    private void Audit(Invoice invoice, string action, string? userId, string userName, string? ipAddress, object values)
    {
        var data = JsonSerializer.SerializeToNode(values)!.AsObject();
        data["By"] = userName;

        _invoices.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = nameof(Invoice),
            EntityId = invoice.InvoiceId.ToString(),
            NewValues = data.ToJsonString(),
            IPAddress = ipAddress is { Length: > 45 } ? ipAddress[..45] : ipAddress,
            CreatedAt = DateTime.Now
        });
    }

    private static string Cut(string text, int max) => text.Length > max ? text[..max] : text;

    private static async Task<PaymentResult> SafeAsync(long invoiceId, Func<Task<PaymentResult>> action)
    {
        try
        {
            return await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            return PaymentResult.Fail("This invoice was changed by someone else at the same time. Please reload and try again.", invoiceId);
        }
        catch (DbUpdateException)
        {
            return PaymentResult.Fail("Could not save. Please try again.", invoiceId);
        }
    }
}
