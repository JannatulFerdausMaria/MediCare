using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _context;

    public AuditLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AuditLog?> GetByIdAsync(long auditLogId)
    {
        return await _context.Set<AuditLog>().FindAsync(auditLogId);
    }

    public async Task<IEnumerable<AuditLog>> GetAllAsync()
    {
        return await _context.Set<AuditLog>().ToListAsync();
    }

    public async Task AddAsync(AuditLog entity)
    {
        await _context.Set<AuditLog>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AuditLog entity)
    {
        _context.Set<AuditLog>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long auditLogId)
    {
        var entity = await _context.Set<AuditLog>().FindAsync(auditLogId);

        if (entity is not null)
        {
            _context.Set<AuditLog>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ------------------------------------------------------------------
    // Audit log viewer (Task 14)
    // ------------------------------------------------------------------

    public async Task<(List<AuditRow> Rows, int Total)> SearchAsync(AuditQuery query)
    {
        var logs = _context.AuditLogs.AsNoTracking();

        if (query.AuditLogId.HasValue)
        {
            logs = logs.Where(a => a.AuditLogId == query.AuditLogId.Value);
        }
        else
        {
            logs = logs.Where(a => a.CreatedAt >= query.Start && a.CreatedAt < query.End);
        }

        if (query.Scope is not null)
        {
            logs = logs.Where(ScopeFilter(query.Scope));
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            logs = logs.Where(a => a.Action == query.Action);
        }

        if (query.EntityNames is { Count: > 0 })
        {
            var names = query.EntityNames.ToList();
            logs = logs.Where(a => names.Contains(a.EntityName));
        }

        if (!string.IsNullOrWhiteSpace(query.EntityId))
        {
            var entityId = query.EntityId.Trim();
            logs = logs.Where(a => a.EntityId == entityId);
        }

        var rows = from a in logs
                   join u in _context.Users on a.UserId equals u.Id into users
                   from u in users.DefaultIfEmpty()
                   select new AuditRow { Log = a, UserName = u != null ? u.FullName : null, UserEmail = u != null ? u.Email : null };

        if (!string.IsNullOrWhiteSpace(query.User))
        {
            var user = query.User.Trim();
            rows = user.Equals(AuditRules.SystemUser, StringComparison.OrdinalIgnoreCase)
                ? rows.Where(r => r.Log.UserId == null)
                : rows.Where(r => (r.UserName != null && r.UserName.Contains(user))
                                  || (r.UserEmail != null && r.UserEmail.Contains(user))
                                  || r.Log.UserId == user);
        }

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var text = query.Text.Trim();
            rows = rows.Where(r => r.Log.Action.Contains(text)
                                   || r.Log.EntityName.Contains(text)
                                   || (r.Log.EntityId != null && r.Log.EntityId.Contains(text))
                                   || (r.Log.IPAddress != null && r.Log.IPAddress.Contains(text))
                                   || (r.Log.NewValues != null && r.Log.NewValues.Contains(text))
                                   || (r.Log.OldValues != null && r.Log.OldValues.Contains(text)));
        }

        var total = await rows.CountAsync();

        var page = await rows
            .OrderByDescending(r => r.Log.AuditLogId)
            .Skip(query.Skip)
            .Take(query.Take)
            .ToListAsync();

        return (page, total);
    }

    // a.UserId in (branch users)  OR  a.NewValues ends with "_branch":3}  (one per branch)
    private static Expression<Func<AuditLog, bool>> ScopeFilter(AuditScopeQuery scope)
    {
        var log = Expression.Parameter(typeof(AuditLog), "a");
        var userIds = scope.UserIds.ToList();

        Expression<Func<AuditLog, bool>> byUser = a => a.UserId != null && userIds.Contains(a.UserId);
        Expression body = Expression.Invoke(byUser, log);

        foreach (var branchId in scope.BranchIds)
        {
            var tag = "\"" + AuditRules.BranchKey + "\":" + branchId + "}";
            Expression<Func<AuditLog, bool>> byBranch = a => a.NewValues != null && a.NewValues.EndsWith(tag);
            body = Expression.OrElse(body, Expression.Invoke(byBranch, log));
        }

        return Expression.Lambda<Func<AuditLog, bool>>(body, log);
    }

    public Task<List<string>> GetActionsAsync()
    {
        return _context.AuditLogs.AsNoTracking()
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(a => a)
            .Take(500)
            .ToListAsync();
    }

    public Task<List<int>> GetActiveBranchIdsAsync(string userId)
    {
        return _context.UserBranches.AsNoTracking()
            .Where(ub => ub.UserId == userId && ub.IsActive)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync();
    }

    public async Task<List<string>> GetBranchUserIdsAsync(IReadOnlyCollection<int> branchIds)
    {
        var ids = branchIds.ToList();

        var staff = await _context.UserBranches.AsNoTracking()
            .Where(ub => ids.Contains(ub.BranchId) && ub.IsActive)
            .Select(ub => ub.UserId)
            .ToListAsync();

        var doctors = await _context.DoctorBranchDepartments.AsNoTracking()
            .Where(d => d.IsActive && d.BranchDepartment != null && ids.Contains(d.BranchDepartment.BranchId)
                        && d.Doctor != null && d.Doctor.UserId != null)
            .Select(d => d.Doctor!.UserId!)
            .ToListAsync();

        return staff.Concat(doctors).Distinct().ToList();
    }

    public Task<Dictionary<int, string>> GetBranchNamesAsync()
    {
        return _context.Branches.AsNoTracking()
            .ToDictionaryAsync(b => b.BranchId, b => b.BranchName);
    }

    public void Add(AuditLog auditLog) => _context.AuditLogs.Add(auditLog);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
