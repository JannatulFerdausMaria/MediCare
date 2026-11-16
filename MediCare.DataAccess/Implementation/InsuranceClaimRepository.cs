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
}
