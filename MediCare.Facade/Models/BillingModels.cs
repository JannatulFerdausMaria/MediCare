using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Facade.Models;

/// <summary>
/// Result of a billing action (create, add item, discount, finalize, cancel ...).
/// Success = false means nothing was saved and Error says why.
/// </summary>
public class BillingResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public string? Message { get; private set; }
    public Invoice? Invoice { get; private set; }

    public static BillingResult Ok(Invoice invoice, string? message = null)
        => new() { Success = true, Invoice = invoice, Message = message };

    public static BillingResult Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>
/// The logged-in user, as the billing engine needs it (who did it, discount limit, approver or not).
/// </summary>
public class BillingUser
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public string? IpAddress { get; set; }

    public bool IsApprover => Roles.Contains(AppRoles.SystemAdministrator) || Roles.Contains(AppRoles.BranchManager);
}

/// <summary>
/// A discount waiting for approval (read back from the AuditLog "InvoiceDiscountRequested" row).
/// </summary>
public class DiscountRequest
{
    public decimal Amount { get; set; }
    public decimal Percent { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public string RequestedByName { get; set; } = string.Empty;
    public decimal RequesterLimit { get; set; }
    public DateTime RequestedAt { get; set; }
}

/// <summary>
/// One line of the invoice history box (created, discount, finalized, cancelled).
/// </summary>
public class InvoiceHistoryEntry
{
    public DateTime At { get; set; }
    public string Action { get; set; } = string.Empty;
    public string By { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Paid / refunded / outstanding (BR-19). Only successful payments and completed refunds count.
/// </summary>
public class InvoiceBalance
{
    public decimal Total { get; set; }
    public decimal Paid { get; set; }
    public decimal Refunded { get; set; }

    // Money the hospital is holding for this invoice now.
    public decimal NetPaid => Paid - Refunded;

    public decimal Outstanding => Math.Max(0, Total - Paid + Refunded);

    // Paid more than the total (e.g. an online payment finished after cash was taken). Refund this part.
    public decimal Overpaid => Math.Max(0, Paid - Refunded - Total);

    // Task 18: amount of the open insurance claim (Submitted = claimed, Approved / Partly approved = approved).
    // The insurer is expected to pay this part, so it is held: the patient / desk cannot take it as a payment.
    public decimal InsuranceHeld { get; set; }

    // Task 18: what the patient still has to pay = Outstanding - insurance held.
    public decimal PatientDue => Math.Max(0, Outstanding - InsuranceHeld);

    // Task 18: money already received from insurers (Payment rows with method Insurance).
    public decimal InsurancePaid { get; set; }
}

/// <summary>
/// Everything the invoice screen and the print page need.
/// </summary>
public class InvoiceDetails
{
    public Invoice Invoice { get; set; } = null!;
    public List<InvoiceItem> Items { get; set; } = new();
    public InvoiceBalance Balance { get; set; } = new();

    // Tax percent used for this invoice's taxable lines (current setting while Draft).
    public decimal TaxPercent { get; set; }

    public DiscountRequest? PendingDiscount { get; set; }
    public string? CancelReason { get; set; }
    public List<InvoiceHistoryEntry> History { get; set; } = new();

    public Appointment? Appointment => Invoice.Appointment;
    public string DoctorName => Appointment?.ScheduleSlot?.DoctorBranchDepartment?.Doctor?.FullName ?? "";
    public string DepartmentName => Appointment?.ScheduleSlot?.DoctorBranchDepartment?.BranchDepartment?.Department?.DepartmentName ?? "";
    public string BranchName => Invoice.Branch?.BranchName ?? "";

    public string BranchAddress
    {
        get
        {
            var b = Invoice.Branch;
            if (b is null) return "";
            return string.Join(", ", new[] { b.AddressLine, b.City, b.Phone }.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
    }

    public decimal DiscountPercent => Invoice.Subtotal == 0 ? 0 : Math.Round(Invoice.DiscountAmount * 100 / Invoice.Subtotal, 2);

    public bool IsDraft => Invoice.Status == InvoiceStatus.Draft;
    public bool IsFinalized => InvoiceStatus.IsFinalized(Invoice.Status);
}
