using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class InsuranceClaimRepository : IInsuranceClaimRepository
{
    private readonly ApplicationDbContext _context;

    public InsuranceClaimRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InsuranceClaim?> GetByIdAsync(long insuranceClaimId)
    {
        return await _context.Set<InsuranceClaim>().FindAsync(insuranceClaimId);
    }

    public async Task<IEnumerable<InsuranceClaim>> GetAllAsync()
    {
        return await _context.Set<InsuranceClaim>().ToListAsync();
    }

    public async Task AddAsync(InsuranceClaim entity)
    {
        await _context.Set<InsuranceClaim>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(InsuranceClaim entity)
    {
        _context.Set<InsuranceClaim>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long insuranceClaimId)
    {
        var entity = await _context.Set<InsuranceClaim>().FindAsync(insuranceClaimId);

        if (entity is not null)
        {
            _context.Set<InsuranceClaim>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- Insurance & Claims (Task 18) ----------------

    public Task<InsuranceClaim?> GetDetailsAsync(long insuranceClaimId)
    {
        // Identity resolution: the claim is also inside Invoice.InsuranceClaims (needed for the balance).
        return _context.InsuranceClaims
            .AsNoTrackingWithIdentityResolution()
            .Include(c => c.InsurancePolicy)
            .Include(c => c.Invoice).ThenInclude(i => i.Patient)
            .Include(c => c.Invoice).ThenInclude(i => i.Branch)
            .Include(c => c.Invoice).ThenInclude(i => i.Payments).ThenInclude(p => p.Refunds)
            .Include(c => c.Invoice).ThenInclude(i => i.InsuranceClaims)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.InsuranceClaimId == insuranceClaimId);
    }

    public async Task<long?> FindInvoiceIdAsync(long insuranceClaimId)
    {
        return await _context.InsuranceClaims.AsNoTracking()
            .Where(c => c.InsuranceClaimId == insuranceClaimId)
            .Select(c => (long?)c.InvoiceId)
            .FirstOrDefaultAsync();
    }

    public async Task<InsurancePolicy?> LockPolicyAsync(long insurancePolicyId)
    {
        var policy = await _context.InsurancePolicies
            .FromSqlInterpolated($"SELECT * FROM InsurancePolicy WITH (UPDLOCK, ROWLOCK) WHERE InsurancePolicyId = {insurancePolicyId}")
            .FirstOrDefaultAsync();

        if (policy is not null)
        {
            await _context.Entry(policy).Collection(p => p.InsuranceClaims).LoadAsync();
        }

        return policy;
    }

    public Task<List<InsuranceClaim>> SearchAsync(string? status, string? text, DateTime? from, DateTime? to,
                                                  IReadOnlyCollection<int>? branchIds, int take)
    {
        var query = _context.InsuranceClaims
            .AsNoTracking()
            .Include(c => c.InsurancePolicy)
            .Include(c => c.Invoice).ThenInclude(i => i.Patient)
            .Include(c => c.Invoice).ThenInclude(i => i.Branch)
            .AsQueryable();

        if (branchIds is not null)
        {
            query = query.Where(c => branchIds.Contains(c.Invoice.BranchId));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(c => c.Status == status);
        }

        if (from.HasValue)
        {
            var f = from.Value.Date;
            query = query.Where(c => c.SubmittedAt >= f);
        }

        if (to.HasValue)
        {
            var t = to.Value.Date.AddDays(1);
            query = query.Where(c => c.SubmittedAt < t);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            var t = text.Trim();
            query = query.Where(c => c.ClaimNo.Contains(t) || c.Invoice.InvoiceNo.Contains(t) ||
                                     c.InsurancePolicy.ProviderName.Contains(t) || c.InsurancePolicy.PolicyNumber.Contains(t) ||
                                     c.Invoice.Patient.FullName.Contains(t) || c.Invoice.Patient.PatientNo.Contains(t) ||
                                     c.Invoice.Patient.Phone.Contains(t));
        }

        return query
            .OrderByDescending(c => c.InsuranceClaimId)
            .Take(take)
            .ToListAsync();
    }

    public Task<List<InsuranceClaim>> GetForPatientAsync(int patientId)
    {
        return _context.InsuranceClaims
            .AsNoTracking()
            .Include(c => c.InsurancePolicy)
            .Include(c => c.Invoice).ThenInclude(i => i.Branch)
            .Where(c => c.InsurancePolicy.PatientId == patientId)
            .OrderByDescending(c => c.InsuranceClaimId)
            .ToListAsync();
    }

    public Task<List<InsurancePolicy>> GetPatientPoliciesAsync(int patientId)
    {
        return _context.InsurancePolicies
            .AsNoTracking()
            .Include(p => p.InsuranceClaims)
            .Where(p => p.PatientId == patientId)
            .OrderByDescending(p => p.ValidTo)
            .ToListAsync();
    }

    public Task<List<int>> GetActiveBranchIdsAsync(string userId)
    {
        return _context.UserBranches.AsNoTracking()
            .Where(ub => ub.UserId == userId && ub.IsActive)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync();
    }
}
