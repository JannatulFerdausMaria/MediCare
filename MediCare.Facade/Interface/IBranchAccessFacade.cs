using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

/// <summary>
/// Task 22 (FR-03): branch-wise data access for staff.
/// </summary>
public interface IBranchAccessFacade
{
    // Branches this user may see. roles = the user's role names.
    Task<BranchScope> GetScopeAsync(string userId, IReadOnlyCollection<string> roles);

    // true when the record is in one of the scope's branches (or does not exist: the screen shows Not Found itself).
    Task<bool> CanAccessAsync(BranchScope scope, BranchRecord record, long id);

    // Keeps only the items whose record is in the scope's branches.
    Task<List<T>> FilterAsync<T>(BranchScope scope, BranchRecord record, IEnumerable<T> items, Func<T, long> id);
}
