using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ReferralRepository : IReferralRepository
{
    private readonly ApplicationDbContext _context;

    public ReferralRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Referral?> GetByIdAsync(long referralId)
    {
        return await _context.Set<Referral>().FindAsync(referralId);
    }

    public async Task<IEnumerable<Referral>> GetAllAsync()
    {
        return await _context.Set<Referral>().ToListAsync();
    }

    public async Task AddAsync(Referral entity)
    {
        await _context.Set<Referral>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Referral entity)
    {
        _context.Set<Referral>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long referralId)
    {
        var entity = await _context.Set<Referral>().FindAsync(referralId);

        if (entity is not null)
        {
            _context.Set<Referral>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
