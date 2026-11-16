namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IInsurancePolicyFacade
{
    Task<InsurancePolicy?> GetByIdAsync(long insurancePolicyId);
    Task<IEnumerable<InsurancePolicy>> GetAllAsync();
    Task AddAsync(InsurancePolicy entity);
    Task UpdateAsync(InsurancePolicy entity);
    Task DeleteAsync(long insurancePolicyId);
}
