namespace MediCare.DataAccess.Interface;

/// <summary>
/// Task 22 (FR-03): reads used to decide which branch a user / record belongs to.
/// </summary>
public interface IBranchAccessRepository
{
    // Active UserBranch rows of a user (only active branches).
    Task<List<int>> GetUserBranchIdsAsync(string userId);

    // Branches where the doctor linked to this login works now (active assignments).
    Task<List<int>> GetDoctorBranchIdsAsync(string userId);

    Task<List<string>> GetBranchNamesAsync(IReadOnlyCollection<int> branchIds);

    // Record id -> BranchId. "kind" is the record type name (see MediCare.Facade.Models.BranchRecord).
    // Ids that do not exist are left out.
    Task<Dictionary<long, int>> GetBranchIdsAsync(string kind, IReadOnlyCollection<long> ids);
}
