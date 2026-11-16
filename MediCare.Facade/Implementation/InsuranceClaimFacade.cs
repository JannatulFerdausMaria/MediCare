using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class InsuranceClaimFacade : IInsuranceClaimFacade
{
    private readonly IInsuranceClaimRepository _repository;

    public InsuranceClaimFacade(IInsuranceClaimRepository repository)
    {
        _repository = repository;
    }

    public Task<InsuranceClaim?> GetByIdAsync(long insuranceClaimId)
    {
        return _repository.GetByIdAsync(insuranceClaimId);
    }

    public Task<IEnumerable<InsuranceClaim>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(InsuranceClaim entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(InsuranceClaim entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long insuranceClaimId)
    {
        return _repository.DeleteAsync(insuranceClaimId);
    }
}
