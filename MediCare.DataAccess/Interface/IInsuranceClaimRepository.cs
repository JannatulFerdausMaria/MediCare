using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IInsuranceClaimRepository
{
    Task<InsuranceClaim?> GetByIdAsync(long insuranceClaimId);
    Task<IEnumerable<InsuranceClaim>> GetAllAsync();
    Task AddAsync(InsuranceClaim entity);
    Task UpdateAsync(InsuranceClaim entity);
    Task DeleteAsync(long insuranceClaimId);
}
