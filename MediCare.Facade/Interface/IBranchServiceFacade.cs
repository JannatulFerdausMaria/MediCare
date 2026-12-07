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

    // ---- Price list (Task 10) ----

    // Price-list rows with branch. branchId = null means all branches.
    Task<List<BranchService>> GetListAsync(int? branchId);

    // Validates and saves a new (BranchServiceId = 0) or edited row. Returns an error text, or null when saved.
    Task<string?> SaveAsync(BranchService input);

    // Turn a price-list row on / off (never deleted, old invoices keep their text and price).
    Task<bool> SetActiveAsync(int branchServiceId, bool isActive);
}
