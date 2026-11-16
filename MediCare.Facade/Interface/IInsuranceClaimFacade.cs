namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IInsuranceClaimFacade
{
    Task<InsuranceClaim?> GetByIdAsync(long insuranceClaimId);
    Task<IEnumerable<InsuranceClaim>> GetAllAsync();
    Task AddAsync(InsuranceClaim entity);
    Task UpdateAsync(InsuranceClaim entity);
    Task DeleteAsync(long insuranceClaimId);
}
