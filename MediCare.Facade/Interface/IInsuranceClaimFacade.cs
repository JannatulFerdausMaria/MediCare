namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IInsuranceClaimFacade
{
    Task<InsuranceClaim?> GetByIdAsync(long insuranceClaimId);
    Task<IEnumerable<InsuranceClaim>> GetAllAsync();
    Task AddAsync(InsuranceClaim entity);
    Task UpdateAsync(InsuranceClaim entity);
    Task DeleteAsync(long insuranceClaimId);

    // ---- Insurance & Claims (Task 18, FR-51): claims and their status ----

    // The logged-in staff member with their branch scope (Branch Manager: own branches only).
    Task<InsuranceViewer> GetViewerAsync(BillingUser user, bool isAdmin, bool isBranchManager, bool isReceptionist);

    // Insurance box of the invoice screen: claims, open claim, usable policies with the max claim amount.
    Task<InvoiceInsuranceInfo> GetInvoiceInsuranceAsync(InvoiceDetails details);

    // Makes a claim (status Submitted) from a finalized invoice. amount null = the max the server allows.
    // The claimed amount is held on the invoice: the patient pays only the rest.
    Task<InsuranceResult> SubmitAsync(long invoiceId, long insurancePolicyId, decimal? amount, string? note, InsuranceViewer viewer);

    // Insurer's answer. approvedAmount = claimed -> Approved; less -> Partially approved. 0 -> use Reject.
    Task<InsuranceResult> ApproveAsync(long claimId, decimal approvedAmount, string? note, InsuranceViewer viewer);
    Task<InsuranceResult> RejectAsync(long claimId, string? reason, InsuranceViewer viewer);

    // Hospital withdraws a claim the insurer has not answered yet (Submitted only).
    Task<InsuranceResult> CancelAsync(long claimId, string? reason, InsuranceViewer viewer);

    // Insurer's money received: adds a Payment (method Insurance) to the invoice, the claim becomes Paid,
    // and the invoice balance / status is updated. amount <= approved amount and <= outstanding.
    Task<InsuranceResult> SettleAsync(long claimId, decimal amount, string? reference, string? idempotencyKey, InsuranceViewer viewer);

    // Claim screen (null = not found, or not in the viewer's branches).
    Task<ClaimDetails?> GetDetailsAsync(long claimId, InsuranceViewer viewer);

    // Claims list with totals by status / provider.
    Task<ClaimSummary> SearchAsync(InsuranceViewer viewer, string? status, string? text, DateTime? from, DateTime? to);

    // CSV / PDF table of the list (same writers as Reports, Task 13). Writes an audit row.
    Task<ReportTable> ExportTableAsync(InsuranceViewer viewer, string? status, string? text, DateTime? from, DateTime? to, string format);

    // Patient portal: claims of one patient.
    Task<List<InsuranceClaim>> GetForPatientAsync(int patientId);

    // Number of open claims in the viewer's scope (menu badge / list).
    Task<int> CountOpenAsync(InsuranceViewer viewer);
}
