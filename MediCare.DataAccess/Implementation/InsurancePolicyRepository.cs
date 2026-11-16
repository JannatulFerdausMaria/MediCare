using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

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
}
