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

    // ---- Price list (Task 10) ----

    // Price-list rows with branch, by branch then name. branchId = null means all branches.
    Task<List<BranchService>> GetListAsync(int? branchId);

    // True when another row of the same branch already uses this code.
    Task<bool> CodeExistsAsync(int branchId, string serviceCode, int exceptBranchServiceId);
}
