using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class ReferralFacade : IReferralFacade
{
    private readonly IReferralRepository _repository;

    public ReferralFacade(IReferralRepository repository)
    {
        _repository = repository;
    }

    public Task<Referral?> GetByIdAsync(long referralId)
    {
        return _repository.GetByIdAsync(referralId);
    }

    public Task<IEnumerable<Referral>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Referral entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Referral entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long referralId)
    {
        return _repository.DeleteAsync(referralId);
    }
}
