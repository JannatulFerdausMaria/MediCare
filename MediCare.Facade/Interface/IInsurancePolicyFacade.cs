namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IInsurancePolicyFacade
{
    Task<InsurancePolicy?> GetByIdAsync(long insurancePolicyId);
    Task<IEnumerable<InsurancePolicy>> GetAllAsync();
    Task AddAsync(InsurancePolicy entity);
    Task UpdateAsync(InsurancePolicy entity);
    Task DeleteAsync(long insurancePolicyId);

    // ---- Insurance & Claims (Task 18, FR-51): patient insurance policies ----

    // One policy (with patient and claims), or null.
    Task<PolicyView?> GetPolicyAsync(long insurancePolicyId);

    // Staff list. status = Active / Inactive / Expired (null = all).
    Task<List<PolicyView>> SearchAsync(string? text, string? status);

    // Policies of one patient, newest first.
    Task<List<PolicyView>> GetForPatientAsync(int patientId);

    // Add (InsurancePolicyId null) or edit a policy. Checks: provider + policy no (unique), coverage 1-100 %,
    // limit >= 0, ValidFrom <= ValidTo (at most 10 years). The patient of a policy never changes.
    Task<InsuranceResult> SaveAsync(PolicyInput input, BillingUser user);

    // Activate / deactivate. Deactivating is refused while the policy has an open claim.
    Task<InsuranceResult> SetActiveAsync(long insurancePolicyId, bool active, BillingUser user);

    // For the form.
    Task<Patient?> GetPatientAsync(int patientId);
    Task<List<string>> GetProviderNamesAsync();

    // "Default coverage percent" setting (Task 15).
    Task<decimal> GetDefaultCoveragePercentAsync();
}
