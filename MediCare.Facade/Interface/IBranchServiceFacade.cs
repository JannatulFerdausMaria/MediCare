namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IBranchServiceFacade
{
    Task<BranchService?> GetByIdAsync(int branchServiceId);
    Task<IEnumerable<BranchService>> GetAllAsync();
    Task AddAsync(BranchService entity);
    Task UpdateAsync(BranchService entity);
    Task DeleteAsync(int branchServiceId);
}
