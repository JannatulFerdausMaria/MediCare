using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IInsurancePolicyRepository
{
    Task<InsurancePolicy?> GetByIdAsync(long insurancePolicyId);
    Task<IEnumerable<InsurancePolicy>> GetAllAsync();
    Task AddAsync(InsurancePolicy entity);
    Task UpdateAsync(InsurancePolicy entity);
    Task DeleteAsync(long insurancePolicyId);

    // ---- Insurance & Claims (Task 18, FR-51) ----

    // One policy with its patient and claims (read-only).
    Task<InsurancePolicy?> GetDetailsAsync(long insurancePolicyId);

    // One policy, tracked (for edit / deactivate).
    Task<InsurancePolicy?> GetForUpdateAsync(long insurancePolicyId);

    // Policies of one patient (newest first) with their claims (read-only).
    Task<List<InsurancePolicy>> GetForPatientAsync(int patientId);

    // Staff list. text = provider, policy no, patient name / no / phone. status = Active / Inactive / Expired.
    Task<List<InsurancePolicy>> SearchAsync(string? text, string? status, DateTime today, int take);

    // True when another policy has the same provider + policy number (unique in the database).
    Task<bool> NumberUsedAsync(string providerName, string policyNumber, long? exceptPolicyId);

    // Provider names already used (for the "provider" suggestions box).
    Task<List<string>> GetProviderNamesAsync();

    Task<Patient?> GetPatientAsync(int patientId);

    void Add(InsurancePolicy policy);
    Task SaveAsync();
}
