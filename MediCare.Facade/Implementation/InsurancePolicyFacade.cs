using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Patient insurance policies (FR-51): provider, policy no, coverage %, coverage limit, valid from / to.
/// Every add / change / activate / deactivate is written to the Audit Log automatically
/// (InsurancePolicyCreated / InsurancePolicyUpdated / InsurancePolicyStatusChanged, Task 14 interceptor).
/// The coverage % is kept at the start of CoverageDetails ("[Coverage 80%] notes"), see InsuranceRules.
/// </summary>
public class InsurancePolicyFacade : IInsurancePolicyFacade
{
    private const int ListSize = 200;

    private readonly IInsurancePolicyRepository _repository;
    private readonly ISystemSettingFacade _settings;

    public InsurancePolicyFacade(IInsurancePolicyRepository repository, ISystemSettingFacade settings)
    {
        _repository = repository;
        _settings = settings;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<InsurancePolicy?> GetByIdAsync(long insurancePolicyId) => _repository.GetByIdAsync(insurancePolicyId);
    public Task<IEnumerable<InsurancePolicy>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(InsurancePolicy entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(InsurancePolicy entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long insurancePolicyId) => _repository.DeleteAsync(insurancePolicyId);

    // ---------------- Read ----------------

    public async Task<PolicyView?> GetPolicyAsync(long insurancePolicyId)
    {
        var policy = await _repository.GetDetailsAsync(insurancePolicyId);
        return policy is null ? null : InsuranceCalculator.ToView(policy, DateTime.Today);
    }

    public async Task<List<PolicyView>> SearchAsync(string? text, string? status)
    {
        var list = await _repository.SearchAsync(text, status, DateTime.Today, ListSize);
        return list.Select(p => InsuranceCalculator.ToView(p, DateTime.Today)).ToList();
    }

    public async Task<List<PolicyView>> GetForPatientAsync(int patientId)
    {
        var list = await _repository.GetForPatientAsync(patientId);
        return list.Select(p => InsuranceCalculator.ToView(p, DateTime.Today)).ToList();
    }

    public Task<Patient?> GetPatientAsync(int patientId) => _repository.GetPatientAsync(patientId);

    public Task<List<string>> GetProviderNamesAsync() => _repository.GetProviderNamesAsync();

    public async Task<decimal> GetDefaultCoveragePercentAsync()
        => Math.Clamp(await _settings.GetDecimalAsync(SettingKeys.InsuranceDefaultCoveragePercent),
                      InsuranceRules.MinCoveragePercent, InsuranceRules.MaxCoveragePercent);

    // ---------------- Save ----------------

    public async Task<InsuranceResult> SaveAsync(PolicyInput input, BillingUser user)
    {
        var provider = Clean(input.ProviderName);
        var number = Clean(input.PolicyNumber);
        var notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        var id = input.InsurancePolicyId ?? 0;

        if (provider is null) return InsuranceResult.Fail("Write the insurance company (provider) name.", id);
        if (provider.Length > InsuranceRules.MaxProviderLength) return InsuranceResult.Fail($"Provider name can be at most {InsuranceRules.MaxProviderLength} characters.", id);
        if (number is null) return InsuranceResult.Fail("Write the policy number.", id);
        if (number.Length > InsuranceRules.MaxPolicyNoLength) return InsuranceResult.Fail($"Policy number can be at most {InsuranceRules.MaxPolicyNoLength} characters.", id);
        if (notes is { Length: > InsuranceRules.MaxNotesLength }) return InsuranceResult.Fail($"Notes can be at most {InsuranceRules.MaxNotesLength} characters.", id);

        var percent = Math.Round(input.CoveragePercent, 2, MidpointRounding.AwayFromZero);
        if (percent < InsuranceRules.MinCoveragePercent || percent > InsuranceRules.MaxCoveragePercent)
        {
            return InsuranceResult.Fail($"Coverage must be {InsuranceRules.MinCoveragePercent:0} to {InsuranceRules.MaxCoveragePercent:0} %.", id);
        }

        decimal? limit = input.CoverageLimit.HasValue ? BillingCalculator.Money(input.CoverageLimit.Value) : null;
        if (limit is < 0 or > InsuranceRules.MaxCoverageLimit)
        {
            return InsuranceResult.Fail("Coverage limit must be 0 or more (leave it empty for no limit).", id);
        }

        var from = input.ValidFrom.Date;
        var to = input.ValidTo.Date;

        if (from == DateTime.MinValue || to == DateTime.MinValue) return InsuranceResult.Fail("Give the valid from and valid to dates.", id);
        if (to < from) return InsuranceResult.Fail("Valid to date must be on or after the valid from date.", id);
        if (to > from.AddYears(InsuranceRules.MaxValidYears)) return InsuranceResult.Fail($"A policy can be valid for at most {InsuranceRules.MaxValidYears} years.", id);

        if (await _repository.NumberUsedAsync(provider, number, input.InsurancePolicyId))
        {
            return InsuranceResult.Fail($"Policy number '{number}' of {provider} is already saved (maybe for another patient). Check the number.", id);
        }

        InsurancePolicy policy;

        if (input.InsurancePolicyId is null)
        {
            var patient = await _repository.GetPatientAsync(input.PatientId);
            if (patient is null || !patient.IsActive) return InsuranceResult.Fail("Patient not found.");

            policy = new InsurancePolicy
            {
                PatientId = patient.PatientId,
                Status = PolicyStatus.Active,
                CreatedAt = DateTime.Now
            };
            _repository.Add(policy);
        }
        else
        {
            policy = (await _repository.GetForUpdateAsync(input.InsurancePolicyId.Value))!;
            if (policy is null) return InsuranceResult.Fail("Policy not found.");
        }

        // A used limit cannot go below what was already claimed / approved / paid on it.
        if (limit.HasValue && policy.InsurancePolicyId > 0)
        {
            var withClaims = await _repository.GetDetailsAsync(policy.InsurancePolicyId);
            var used = withClaims is null ? 0 : InsuranceCalculator.UsedOnPolicy(withClaims);

            if (limit.Value < used)
            {
                return InsuranceResult.Fail($"Coverage limit cannot be less than what is already claimed on this policy ({used:0.00}).", id);
            }
        }

        policy.ProviderName = provider;
        policy.PolicyNumber = number;
        policy.CoverageDetails = InsuranceRules.WriteCoverage(percent, notes);
        policy.CoverageLimit = limit;
        policy.ValidFrom = from;
        policy.ValidTo = to;

        try
        {
            await _repository.SaveAsync();
        }
        catch (DbUpdateException)
        {
            return InsuranceResult.Fail("Could not save. The same provider + policy number may already exist. Please check and try again.", id);
        }

        return InsuranceResult.Ok(policy.InsurancePolicyId,
            input.InsurancePolicyId is null
                ? $"Policy {number} ({provider}) added: {percent:0.##}% coverage, valid {from:dd MMM yyyy} to {to:dd MMM yyyy}."
                : $"Policy {number} ({provider}) saved. Changes apply to new claims.");
    }

    public async Task<InsuranceResult> SetActiveAsync(long insurancePolicyId, bool active, BillingUser user)
    {
        var details = await _repository.GetDetailsAsync(insurancePolicyId);
        if (details is null) return InsuranceResult.Fail("Policy not found.");

        if (!active && details.InsuranceClaims.Any(c => ClaimStatus.IsOpen(c.Status)))
        {
            return InsuranceResult.Fail("This policy has an open claim. Finish it (paid / rejected) or withdraw it first.", insurancePolicyId);
        }

        var policy = await _repository.GetForUpdateAsync(insurancePolicyId);
        if (policy is null) return InsuranceResult.Fail("Policy not found.");

        var status = active ? PolicyStatus.Active : PolicyStatus.Inactive;
        if (policy.Status == status) return InsuranceResult.Ok(insurancePolicyId, $"Policy is already {status.ToLower()}.");

        policy.Status = status;
        await _repository.SaveAsync();

        return InsuranceResult.Ok(insurancePolicyId, active
            ? $"Policy {policy.PolicyNumber} is active again."
            : $"Policy {policy.PolicyNumber} deactivated. It cannot be used for new claims.");
    }

    private static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
