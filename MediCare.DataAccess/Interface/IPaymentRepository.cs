using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(long paymentId);
    Task<IEnumerable<Payment>> GetAllAsync();
    Task AddAsync(Payment entity);
    Task UpdateAsync(Payment entity);
    Task DeleteAsync(long paymentId);

    // ---- Payment & Refund module (Task 11) ----
    // Changes are always made inside IInvoiceRepository.RunInTransactionAsync after
    // IInvoiceRepository.LockForUpdateAsync(invoiceId), so two payments / refunds of one invoice never overlap.
    // Both repositories share the same DbContext, so IInvoiceRepository.SaveAsync saves these rows too.

    // Invoice id of an online payment, found by the gateway checkout session id (read-only).
    Task<long?> FindInvoiceIdByGatewayTxnAsync(string gatewayName, string gatewayTxnId);

    // Online payment with its invoice, patient and branch, for the checkout page (read-only).
    Task<Payment?> GetByGatewayTxnAsync(string gatewayName, string gatewayTxnId);

    // One payment with invoice (patient, branch) and refunds (with users), for the money receipt (read-only).
    Task<Payment?> GetReceiptAsync(long paymentId);

    // True when a successful payment with this method already used this reference (POS no. / mobile txn ID).
    Task<bool> ReferenceUsedAsync(string paymentMethod, string reference);

    // Staff payment list. date = paid on that day (or started, for unfinished online payments).
    Task<List<Payment>> SearchAsync(DateTime? date, string? method, string? status, string? text);

    // Refunds, newest first. status null = all. date = asked on that day (Requested / Rejected) or completed that day.
    Task<List<Refund>> GetRefundsAsync(DateTime? date, string? status);

    // One refund with its payment (read-only), to find the invoice to lock.
    Task<Refund?> GetRefundAsync(long refundId);

    void Add(Payment payment);
    void Add(Refund refund);
}
