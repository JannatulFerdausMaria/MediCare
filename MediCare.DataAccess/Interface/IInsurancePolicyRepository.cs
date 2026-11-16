using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IInsurancePolicyRepository
{
    Task<InsurancePolicy?> GetByIdAsync(long insurancePolicyId);
    Task<IEnumerable<InsurancePolicy>> GetAllAsync();
    Task AddAsync(InsurancePolicy entity);
    Task UpdateAsync(InsurancePolicy entity);
    Task DeleteAsync(long insurancePolicyId);
}
