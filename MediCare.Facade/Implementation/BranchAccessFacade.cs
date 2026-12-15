using MediCare.DataAccess.Interface;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Task 22 (FR-03): decides which branches a staff user may work on (UserBranch), and checks records.
/// </summary>
public class BranchAccessFacade : IBranchAccessFacade
{
    private readonly IBranchAccessRepository _repository;

    public BranchAccessFacade(IBranchAccessRepository repository)
    {
        _repository = repository;
    }

    public async Task<BranchScope> GetScopeAsync(string userId, IReadOnlyCollection<string> roles)
    {
        var set = roles.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (set.Contains(AppRoles.SystemAdministrator))
            return BranchScope.All();

        // Branch Manager / Receptionist must have a branch: their screens show only that branch.
        var branchRequired = set.Any(AppRoles.NeedsBranch);

        var ids = await _repository.GetUserBranchIdsAsync(userId);

        if (ids.Count == 0 && !branchRequired)
        {
            // Doctor / Nurse / Accountant without a branch: all branches (same as the role dashboards).
            return BranchScope.All();
        }

        if (ids.Count > 0 && set.Contains(AppRoles.Doctor))
        {
            // A doctor can always work where they are assigned (their own queue / consultations).
            ids = ids.Union(await _repository.GetDoctorBranchIdsAsync(userId)).ToList();
        }

        return new BranchScope
        {
            AllBranches = false,
            BranchIds = ids,
            BranchNames = ids.Count > 0 ? await _repository.GetBranchNamesAsync(ids) : new List<string>()
        };
    }

    public async Task<bool> CanAccessAsync(BranchScope scope, BranchRecord record, long id)
    {
        if (scope.AllBranches) return true;

        var map = await _repository.GetBranchIdsAsync(record.ToString(), new[] { id });

        // Not found: let the screen answer "Not Found" as before.
        return !map.TryGetValue(id, out var branchId) || scope.CanSee(branchId);
    }

    public async Task<List<T>> FilterAsync<T>(BranchScope scope, BranchRecord record, IEnumerable<T> items, Func<T, long> id)
    {
        var list = items.ToList();

        if (scope.AllBranches || list.Count == 0) return list;
        if (scope.HasNoBranch) return new List<T>();

        var map = await _repository.GetBranchIdsAsync(record.ToString(), list.Select(id).ToList());

        return list.Where(x => map.TryGetValue(id(x), out var branchId) && scope.CanSee(branchId)).ToList();
    }
}
