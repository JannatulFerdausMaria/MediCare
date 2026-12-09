using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.DataAccess.Models;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IAuditLogRepository
{
    Task<AuditLog?> GetByIdAsync(long auditLogId);
    Task<IEnumerable<AuditLog>> GetAllAsync();
    Task AddAsync(AuditLog entity);
    Task UpdateAsync(AuditLog entity);
    Task DeleteAsync(long auditLogId);

    // ---------------- Audit log viewer (Task 14) ----------------

    // Newest first. Total = all matching rows (for paging).
    Task<(List<AuditRow> Rows, int Total)> SearchAsync(AuditQuery query);

    // Distinct Action values (for the filter dropdown).
    Task<List<string>> GetActionsAsync();

    // Branch Manager: their active branches (UserBranch).
    Task<List<int>> GetActiveBranchIdsAsync(string userId);

    // Users who work in these branches: UserBranch + doctors assigned to the branch.
    Task<List<string>> GetBranchUserIdsAsync(IReadOnlyCollection<int> branchIds);

    Task<Dictionary<int, string>> GetBranchNamesAsync();

    void Add(AuditLog auditLog);
    Task SaveAsync();
}
