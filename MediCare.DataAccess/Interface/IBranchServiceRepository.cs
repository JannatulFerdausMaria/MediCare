using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IBranchServiceRepository
{
    Task<BranchService?> GetByIdAsync(int branchServiceId);
    Task<IEnumerable<BranchService>> GetAllAsync();
    Task AddAsync(BranchService entity);
    Task UpdateAsync(BranchService entity);
    Task DeleteAsync(int branchServiceId);
}
