using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class InsurancePolicyFacade : IInsurancePolicyFacade
{
    private readonly IInsurancePolicyRepository _repository;

    public InsurancePolicyFacade(IInsurancePolicyRepository repository)
    {
        _repository = repository;
    }

    public Task<InsurancePolicy?> GetByIdAsync(long insurancePolicyId)
    {
        return _repository.GetByIdAsync(insurancePolicyId);
    }

    public Task<IEnumerable<InsurancePolicy>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(InsurancePolicy entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(InsurancePolicy entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long insurancePolicyId)
    {
        return _repository.DeleteAsync(insurancePolicyId);
    }
}
