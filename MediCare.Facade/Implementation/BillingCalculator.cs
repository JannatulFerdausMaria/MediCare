using MediCare.Entities;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// All invoice money is calculated here, on the server (FR-45, BR-18). The screen only shows the result.
///   line gross   = quantity x unit price
///   discount     = invoice discount shared over the lines by their gross amount
///   tax          = (gross - discount share) x tax % (taxable lines only, consultation is exempt)
///   line total   = gross - discount share + tax
///   Total        = Subtotal - Discount + Tax
/// Every amount is rounded to 2 decimals (half away from zero). The rounding rest goes to the biggest line,
/// so the line discounts always add up exactly to the invoice discount.
/// </summary>
public static class BillingCalculator
{
    public static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal Gross(InvoiceItem item) => Money(item.Quantity * item.UnitPrice);

    public static void Recalculate(Invoice invoice, IList<InvoiceItem> items, decimal discountAmount, decimal taxPercent)
    {
        var gross = items.Select(Gross).ToList();
        var subtotal = gross.Sum();
        var discount = Math.Clamp(Money(discountAmount), 0, subtotal);

        // Share the discount by line size.
        var shares = new decimal[items.Count];

        if (discount > 0)
        {
            for (var i = 0; i < items.Count; i++)
            {
                shares[i] = Money(discount * gross[i] / subtotal);
            }

            var rest = discount - shares.Sum();

            if (rest != 0)
            {
                var biggest = gross.IndexOf(gross.Max());
                shares[biggest] = Math.Clamp(shares[biggest] + rest, 0, gross[biggest]);
            }
        }

        decimal taxTotal = 0;

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var taxable = gross[i] - shares[i];
            var tax = InvoiceItemType.IsTaxable(item.ItemType) ? Money(taxable * taxPercent / 100) : 0;

            item.DiscountAmount = shares[i];
            item.TaxAmount = tax;
            item.LineTotal = taxable + tax;
            taxTotal += tax;
        }

        invoice.Subtotal = subtotal;
        invoice.DiscountAmount = shares.Sum();
        invoice.TaxAmount = taxTotal;
        invoice.TotalAmount = subtotal - invoice.DiscountAmount + taxTotal;
    }

    // Discount typed as percent or amount -> amount (rounded). Null = invalid input (error text in 'error').
    public static decimal? DiscountAmount(string type, decimal value, decimal subtotal, out string? error)
    {
        error = null;

        if (value < 0)
        {
            error = "Discount cannot be negative.";
            return null;
        }

        if (type == DiscountType.Percent)
        {
            if (value > 100)
            {
                error = "Discount percent can be at most 100.";
                return null;
            }

            return Money(subtotal * value / 100);
        }

        if (type == DiscountType.Amount)
        {
            var amount = Money(value);

            if (amount > subtotal)
            {
                error = $"Discount ({amount:0.00}) cannot be more than the subtotal ({subtotal:0.00}).";
                return null;
            }

            return amount;
        }

        error = "Choose percent or amount.";
        return null;
    }

    public static decimal Percent(decimal amount, decimal subtotal)
        => subtotal == 0 ? 0 : Math.Round(amount * 100 / subtotal, 2, MidpointRounding.AwayFromZero);

    // Payment hook (BR-19): status of a finalized invoice from its balance. Used by the Payment module (Task 11).
    public static string PaymentStatusFor(decimal total, decimal paid, decimal refunded)
    {
        var net = paid - refunded;

        if (net <= 0) return total <= 0 ? InvoiceStatus.Paid : InvoiceStatus.Unpaid;
        return net >= total ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
    }

    public static InvoiceBalance Balance(Invoice invoice)
    {
        var successful = invoice.Payments.Where(p => p.Status == PaymentStatus.Successful).ToList();

        var balance = new InvoiceBalance
        {
            Total = invoice.TotalAmount,
            Paid = successful.Sum(p => p.Amount),
            Refunded = successful.SelectMany(p => p.Refunds).Where(r => r.Status == RefundStatus.Completed).Sum(r => r.RefundAmount),
            InsurancePaid = successful.Where(p => p.PaymentMethod == PaymentMethod.Insurance).Sum(p => p.Amount)
        };

        // Task 18: an open claim holds its amount, never more than what is still outstanding.
        balance.InsuranceHeld = Math.Min(balance.Outstanding, InsuranceCalculator.HeldAmount(invoice.InsuranceClaims));

        return balance;
    }
}
