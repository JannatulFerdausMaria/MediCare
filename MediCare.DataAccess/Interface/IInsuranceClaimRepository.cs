using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IInsuranceClaimRepository
{
    Task<InsuranceClaim?> GetByIdAsync(long insuranceClaimId);
    Task<IEnumerable<InsuranceClaim>> GetAllAsync();
    Task AddAsync(InsuranceClaim entity);
    Task UpdateAsync(InsuranceClaim entity);
    Task DeleteAsync(long insuranceClaimId);

    // ---- Insurance & Claims (Task 18, FR-51) ----
    // Claim changes run inside the invoice transaction (IInvoiceRepository.RunInTransactionAsync + LockForUpdateAsync),
    // so a claim, a desk payment and a refund of the same invoice never overlap.

    // One claim with invoice (patient, branch, payments), policy and patient (read-only).
    Task<InsuranceClaim?> GetDetailsAsync(long insuranceClaimId);

    // Invoice id of a claim (null = no such claim).
    Task<long?> FindInvoiceIdAsync(long insuranceClaimId);

    // Locks one policy row (UPDLOCK) until the transaction ends and returns it tracked with its claims.
    // Two claims on the same policy at the same time cannot both use the last of the coverage limit.
    Task<InsurancePolicy?> LockPolicyAsync(long insurancePolicyId);

    // Staff list. branchIds null = all branches. from / to = claim submitted date.
    Task<List<InsuranceClaim>> SearchAsync(string? status, string? text, DateTime? from, DateTime? to,
                                           IReadOnlyCollection<int>? branchIds, int take);

    // Claims of one patient (all policies), newest first.
    Task<List<InsuranceClaim>> GetForPatientAsync(int patientId);

    // Active policies of a patient (status Active; validity is checked by the facade).
    Task<List<InsurancePolicy>> GetPatientPoliciesAsync(int patientId);

    // Branches given to a user (UserBranch, active). Used for the Branch Manager scope.
    Task<List<int>> GetActiveBranchIdsAsync(string userId);
}
