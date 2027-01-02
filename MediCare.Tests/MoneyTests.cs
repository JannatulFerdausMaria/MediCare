using System.Text.Json;
using MediCare.Entities;
using MediCare.Facade.Implementation;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Tests;

/// <summary>Invoice calculation (FR-45, BR-18, BR-19). No database needed.</summary>
public class BillingCalculatorTests
{
    private static InvoiceItem Item(string type, decimal quantity, decimal price) => new() { ItemType = type, Quantity = quantity, UnitPrice = price };

    [Fact]
    public void Total_is_subtotal_minus_discount_plus_tax_and_consultation_has_no_tax()
    {
        var invoice = new Invoice();
        var items = new List<InvoiceItem> { Item(InvoiceItemType.Consultation, 1, 1000), Item(InvoiceItemType.Test, 2, 500) };

        BillingCalculator.Recalculate(invoice, items, discountAmount: 200, taxPercent: 5);

        Assert.Equal(2000, invoice.Subtotal);
        Assert.Equal(200, invoice.DiscountAmount);
        Assert.Equal(0, items[0].TaxAmount);
        Assert.Equal(45, invoice.TaxAmount);          // 5% of (1000 - 100)
        Assert.Equal(1845, invoice.TotalAmount);
    }

    [Fact]
    public void Rounded_line_discounts_add_up_to_the_invoice_discount()
    {
        var invoice = new Invoice();
        var items = Enumerable.Range(0, 3).Select(_ => Item(InvoiceItemType.Service, 1, 33.33m)).ToList();

        BillingCalculator.Recalculate(invoice, items, 10, 0);

        Assert.Equal(10, items.Sum(i => i.DiscountAmount));
        Assert.Equal(invoice.TotalAmount, items.Sum(i => i.LineTotal));
    }

    [Theory]
    [InlineData("Percent", 10, 100)]
    [InlineData("Amount", 250, 250)]
    [InlineData("Percent", 101, null)]
    [InlineData("Amount", 1001, null)]
    [InlineData("Amount", -1, null)]
    public void Discount_input_is_checked(string type, int value, int? expected)
        => Assert.Equal(expected, BillingCalculator.DiscountAmount(type, value, 1000, out _));

    [Theory]
    [InlineData(0, 0, InvoiceStatus.Unpaid)]
    [InlineData(400, 0, InvoiceStatus.PartiallyPaid)]
    [InlineData(1000, 0, InvoiceStatus.Paid)]
    [InlineData(1000, 300, InvoiceStatus.PartiallyPaid)]
    [InlineData(1000, 1000, InvoiceStatus.Unpaid)]
    public void Invoice_status_follows_the_balance(int paid, int refunded, string expected)
        => Assert.Equal(expected, BillingCalculator.PaymentStatusFor(1000, paid, refunded));
}

/// <summary>Payments (FR-47 to FR-49, BR-19 to BR-21, TC-14, TC-15, TC-21).</summary>
[Collection("Database")]
public class PaymentTests(TestDatabase db)
{
    private const string Secret = "test-secret";
    private readonly BillingUser _desk = new() { UserName = "desk" };

    private async Task<long> NewInvoiceAsync(decimal total = 1000)
    {
        var patient = await db.NewPatientAsync();
        return await db.DbAsync(async x =>
        {
            var invoice = new Invoice
            {
                InvoiceNo = "INV-" + Guid.NewGuid().ToString("N")[..12], PatientId = patient, BranchId = db.BranchId,
                Subtotal = total, TotalAmount = total, Status = InvoiceStatus.Unpaid, IssuedAt = DateTime.Now, FinalizedAt = DateTime.Now
            };
            x.Add(invoice);
            await x.SaveChangesAsync();
            return invoice.InvoiceId;
        });
    }

    private static string Key() => Guid.NewGuid().ToString("N");

    private Task<PaymentResult> CashAsync(long invoice, decimal amount, string key)
        => db.RunAsync<IPaymentFacade, PaymentResult>(f => f.RecordDeskPaymentAsync(invoice, amount, PaymentMethod.Cash, null, key, _desk));

    private Task<Invoice> LoadAsync(long id) => db.DbAsync(x => x.Invoices.Include(i => i.Payments).SingleAsync(i => i.InvoiceId == id));

    private Task<WebhookResult> WebhookAsync(string session, decimal amount, string eventId, string? signature = null)
    {
        var body = JsonSerializer.Serialize(new
        {
            id = eventId, type = GatewayEventType.PaymentSucceeded,
            data = new { session_id = session, amount, currency = PaymentRules.Currency }
        });
        return db.RunAsync<IPaymentFacade, WebhookResult>(
            f => f.HandleSandboxWebhookAsync(body, signature ?? SandboxGatewayClient.Sign(body, Secret), Secret));
    }

    private async Task<(long Invoice, string Session)> CheckoutAsync()
    {
        var invoice = await NewInvoiceAsync();
        var started = await db.RunAsync<IPaymentFacade, PaymentResult>(f => f.StartOnlineAsync(invoice, 1000, Key(), _desk, null));
        Assert.True(started.Success);
        return (invoice, (await LoadAsync(invoice)).Payments.Single().GatewayTxnId!);
    }

    [Fact]
    public async Task Same_form_sent_many_times_is_one_payment()
    {
        var invoice = await NewInvoiceAsync();
        var key = Key();

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CashAsync(invoice, 400, key)));

        Assert.Equal(400, Assert.Single((await LoadAsync(invoice)).Payments).Amount);
    }

    [Fact]
    public async Task Partial_payments_then_paid_and_overpayment_is_blocked()
    {
        var invoice = await NewInvoiceAsync();

        Assert.True((await CashAsync(invoice, 400, Key())).Success);
        Assert.Equal(InvoiceStatus.PartiallyPaid, (await LoadAsync(invoice)).Status);
        Assert.False((await CashAsync(invoice, 601, Key())).Success);
        Assert.True((await CashAsync(invoice, 600, Key())).Success);
        Assert.Equal(InvoiceStatus.Paid, (await LoadAsync(invoice)).Status);
    }

    [Fact]
    public async Task Same_webhook_five_times_in_parallel_is_one_payment()
    {
        var (invoice, session) = await CheckoutAsync();
        var eventId = "evt_" + Key();

        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => WebhookAsync(session, 1000, eventId)));

        Assert.All(answers, a => Assert.Equal(200, a.StatusCode));
        var saved = await LoadAsync(invoice);
        Assert.Equal(PaymentStatus.Successful, Assert.Single(saved.Payments).Status);
        Assert.Equal(InvoiceStatus.Paid, saved.Status);
        Assert.Equal(1, await db.DbAsync(x => x.WebhookEvents.CountAsync(e => e.EventId == eventId)));
    }

    [Fact]
    public async Task Wrong_amount_or_wrong_signature_is_never_successful()
    {
        var (invoice, session) = await CheckoutAsync();

        await WebhookAsync(session, 1, "evt_" + Key());
        Assert.Equal(401, (await WebhookAsync(session, 1000, "evt_" + Key(), "sha256=bad")).StatusCode);

        Assert.NotEqual(PaymentStatus.Successful, (await LoadAsync(invoice)).Payments.Single().Status);
    }
}
