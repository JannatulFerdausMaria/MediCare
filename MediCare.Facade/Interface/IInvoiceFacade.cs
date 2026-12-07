namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IInvoiceFacade
{
    Task<Invoice?> GetByIdAsync(long invoiceId);
    Task<IEnumerable<Invoice>> GetAllAsync();
    Task AddAsync(Invoice entity);
    Task UpdateAsync(Invoice entity);
    Task DeleteAsync(long invoiceId);

    // ---- Billing & Invoice (Task 10, FR-45, FR-46) ----

    // Makes a Draft invoice for an appointment (consultation fee line added by itself).
    // If the appointment already has an open / finalized invoice, returns that one.
    Task<BillingResult> CreateForAppointmentAsync(long appointmentId, BillingUser user);

    Task<InvoiceDetails?> GetDetailsAsync(long invoiceId);

    Task<List<Invoice>> SearchAsync(DateTime? date, string? status, string? text, int? branchId);

    Task<List<Invoice>> GetForPatientAsync(int patientId, bool finalizedOnly);

    // Appointments of one day that can be billed, with their invoices.
    Task<List<Appointment>> GetAppointmentsToBillAsync(DateTime date, int? branchId);

    // Price list of the invoice's branch (for the "Add service" dropdown).
    Task<List<BranchService>> GetServicesForBranchAsync(int branchId);

    // Draft changes. Any item change removes an applied discount (it must be given again).
    Task<BillingResult> AddServiceAsync(long invoiceId, int branchServiceId, decimal quantity, BillingUser user);
    Task<BillingResult> AddManualItemAsync(long invoiceId, string itemType, string description, decimal quantity, decimal unitPrice, BillingUser user);
    Task<BillingResult> AddConsultationFeeAsync(long invoiceId, BillingUser user);
    Task<BillingResult> RemoveItemAsync(long invoiceId, long invoiceItemId, BillingUser user);

    // Discount (FR-46). Within the user's limit -> applied now. Above it -> PendingApproval.
    // value 0 removes the discount.
    Task<BillingResult> ApplyDiscountAsync(long invoiceId, string discountType, decimal value, string? reason, BillingUser user);
    Task<BillingResult> ApproveDiscountAsync(long invoiceId, string? note, BillingUser user);
    Task<BillingResult> RejectDiscountAsync(long invoiceId, string? reason, BillingUser user);

    // Lock the invoice (no more changes). Status becomes Unpaid (or Paid when the total is 0).
    Task<BillingResult> FinalizeAsync(long invoiceId, BillingUser user);

    // Cancel with a reason (kept forever). Finalized ones: approvers only, and only when nothing is paid.
    Task<BillingResult> CancelAsync(long invoiceId, string? reason, BillingUser user);

    // Highest discount percent the user can give without approval (from settings or defaults).
    Task<decimal> GetDiscountLimitAsync(IEnumerable<string> roles);

    // Current tax (VAT) percent for taxable lines.
    Task<decimal> GetTaxPercentAsync();
}
