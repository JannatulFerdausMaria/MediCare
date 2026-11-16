namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IReferralFacade
{
    Task<Referral?> GetByIdAsync(long referralId);
    Task<IEnumerable<Referral>> GetAllAsync();
    Task AddAsync(Referral entity);
    Task UpdateAsync(Referral entity);
    Task DeleteAsync(long referralId);
}
