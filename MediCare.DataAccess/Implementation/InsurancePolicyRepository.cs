using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class InsurancePolicyRepository : IInsurancePolicyRepository
{
    private readonly ApplicationDbContext _context;

    public InsurancePolicyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InsurancePolicy?> GetByIdAsync(long insurancePolicyId)
    {
        return await _context.Set<InsurancePolicy>().FindAsync(insurancePolicyId);
    }

    public async Task<IEnumerable<InsurancePolicy>> GetAllAsync()
    {
        return await _context.Set<InsurancePolicy>().ToListAsync();
    }

    public async Task AddAsync(InsurancePolicy entity)
    {
        await _context.Set<InsurancePolicy>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(InsurancePolicy entity)
    {
        _context.Set<InsurancePolicy>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long insurancePolicyId)
    {
        var entity = await _context.Set<InsurancePolicy>().FindAsync(insurancePolicyId);

        if (entity is not null)
        {
            _context.Set<InsurancePolicy>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- Insurance & Claims (Task 18) ----------------

    public Task<InsurancePolicy?> GetDetailsAsync(long insurancePolicyId)
    {
        return _context.InsurancePolicies
            .AsNoTracking()
            .Include(p => p.Patient)
            .Include(p => p.InsuranceClaims).ThenInclude(c => c.Invoice).ThenInclude(i => i.Branch)
            .FirstOrDefaultAsync(p => p.InsurancePolicyId == insurancePolicyId);
    }

    public Task<InsurancePolicy?> GetForUpdateAsync(long insurancePolicyId)
    {
        return _context.InsurancePolicies
            .Include(p => p.Patient)
            .FirstOrDefaultAsync(p => p.InsurancePolicyId == insurancePolicyId);
    }

    public Task<List<InsurancePolicy>> GetForPatientAsync(int patientId)
    {
        return _context.InsurancePolicies
            .AsNoTracking()
            .Include(p => p.InsuranceClaims).ThenInclude(c => c.Invoice)
            .Where(p => p.PatientId == patientId)
            .OrderByDescending(p => p.ValidTo)
            .ThenByDescending(p => p.InsurancePolicyId)
            .ToListAsync();
    }

    public Task<List<InsurancePolicy>> SearchAsync(string? text, string? status, DateTime today, int take)
    {
        var query = _context.InsurancePolicies
            .AsNoTracking()
            .Include(p => p.Patient)
            .Include(p => p.InsuranceClaims)
            .AsQueryable();

        var day = today.Date;

        if (status == PolicyStatus.Expired)
        {
            query = query.Where(p => p.Status == PolicyStatus.Active && p.ValidTo < day);
        }
        else if (status == PolicyStatus.Active)
        {
            query = query.Where(p => p.Status == PolicyStatus.Active && p.ValidTo >= day);
        }
        else if (status == PolicyStatus.Inactive)
        {
            query = query.Where(p => p.Status == PolicyStatus.Inactive);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            var t = text.Trim();
            query = query.Where(p => p.ProviderName.Contains(t) || p.PolicyNumber.Contains(t) ||
                                     p.Patient.FullName.Contains(t) || p.Patient.PatientNo.Contains(t) ||
                                     p.Patient.Phone.Contains(t));
        }

        return query
            .OrderByDescending(p => p.InsurancePolicyId)
            .Take(take)
            .ToListAsync();
    }

    public Task<bool> NumberUsedAsync(string providerName, string policyNumber, long? exceptPolicyId)
    {
        return _context.InsurancePolicies.AsNoTracking()
            .AnyAsync(p => p.ProviderName == providerName && p.PolicyNumber == policyNumber &&
                           (exceptPolicyId == null || p.InsurancePolicyId != exceptPolicyId));
    }

    public Task<List<string>> GetProviderNamesAsync()
    {
        return _context.InsurancePolicies.AsNoTracking()
            .Select(p => p.ProviderName)
            .Distinct()
            .OrderBy(n => n)
            .Take(100)
            .ToListAsync();
    }

    public Task<Patient?> GetPatientAsync(int patientId)
    {
        return _context.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == patientId);
    }

    public void Add(InsurancePolicy policy) => _context.InsurancePolicies.Add(policy);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
