using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class AIInteractionLogRepository : IAIInteractionLogRepository
{
    private readonly ApplicationDbContext _context;

    public AIInteractionLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AIInteractionLog?> GetByIdAsync(long aIInteractionLogId)
    {
        return await _context.Set<AIInteractionLog>().FindAsync(aIInteractionLogId);
    }

    public async Task<IEnumerable<AIInteractionLog>> GetAllAsync()
    {
        return await _context.Set<AIInteractionLog>().ToListAsync();
    }

    public async Task AddAsync(AIInteractionLog entity)
    {
        await _context.Set<AIInteractionLog>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AIInteractionLog entity)
    {
        _context.Set<AIInteractionLog>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long aIInteractionLogId)
    {
        var entity = await _context.Set<AIInteractionLog>().FindAsync(aIInteractionLogId);

        if (entity is not null)
        {
            _context.Set<AIInteractionLog>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- MediCare AI Assistant (Task 16) ----------------

    public void Add(AIInteractionLog log) => _context.Set<AIInteractionLog>().Add(log);

    public void Add(AuditLog auditLog) => _context.Set<AuditLog>().Add(auditLog);

    public Task SaveAsync() => _context.SaveChangesAsync();

    public Task<AIInteractionLog?> GetForUpdateAsync(long aIInteractionLogId)
        => _context.Set<AIInteractionLog>().FirstOrDefaultAsync(l => l.AIInteractionLogId == aIInteractionLogId);

    public Task<int> CountSinceAsync(string userId, DateTime since)
        => _context.Set<AIInteractionLog>().AsNoTracking()
            // Chat box questions (Task 28) have their own limit, so they do not use up the daily AI requests.
            .CountAsync(l => l.UserId == userId && l.CreatedAt >= since
                             && l.Purpose != AiPurpose.ChatBox && l.Purpose != AiPurpose.ChatBoxEmergency);

    public Task<List<AIInteractionLog>> GetRecentAsync(string userId, IReadOnlyCollection<string> purposes, DateTime since, int take)
        => _context.Set<AIInteractionLog>().AsNoTracking()
            .Where(l => l.UserId == userId && purposes.Contains(l.Purpose) && l.CreatedAt >= since)
            .OrderByDescending(l => l.AIInteractionLogId)
            .Take(take)
            .ToListAsync();

    public Task<List<AIInteractionLog>> GetForConsultationAsync(long consultationId, string purpose, string? status)
    {
        var query = _context.Set<AIInteractionLog>().AsNoTracking()
            .Where(l => l.ConsultationId == consultationId && l.Purpose == purpose);

        if (status is not null)
        {
            query = query.Where(l => l.ApprovalStatus == status);
        }

        return query.OrderByDescending(l => l.AIInteractionLogId).ToListAsync();
    }

    public async Task<(List<AiLogRow> Rows, int Total)> SearchAsync(AiLogQuery query)
    {
        var rows = Rows(Filter(query));
        var total = await rows.CountAsync();

        var page = await rows
            .OrderByDescending(r => r.Log.AIInteractionLogId)
            .Skip(query.Skip)
            .Take(query.Take)
            .ToListAsync();

        return (page, total);
    }

    public Task<AiLogRow?> GetRowAsync(long aIInteractionLogId)
        => Rows(_context.Set<AIInteractionLog>().AsNoTracking().Where(l => l.AIInteractionLogId == aIInteractionLogId))
            .FirstOrDefaultAsync();

    public async Task<List<AiCountRow>> CountByAsync(AiLogQuery query, string groupBy)
    {
        var logs = Filter(query);

        var grouped = groupBy switch
        {
            // Only doctor drafts really need approval; other rows are answers only.
            "Status" => logs.Where(l => l.Purpose == AiPurpose.DoctorNoteDraft).GroupBy(l => l.ApprovalStatus),
            "Role" => logs.GroupBy(l => l.UserRole),
            _ => logs.GroupBy(l => l.Purpose)
        };

        return await grouped
            .Select(g => new AiCountRow { Key = g.Key, Count = g.Count() })
            .OrderByDescending(r => r.Count)
            .ToListAsync();
    }

    public virtual async Task<List<string>?> GetAllowedApprovalStatusesAsync()
    {
        try
        {
            // Example definition: ([ApprovalStatus]='Rejected' OR [ApprovalStatus]='Approved' OR [ApprovalStatus]='Pending')
            var definitions = await _context.Database
                .SqlQueryRaw<string>(
                    "SELECT definition AS [Value] FROM sys.check_constraints " +
                    "WHERE parent_object_id = OBJECT_ID('dbo.AIInteractionLog')")
                .ToListAsync();

            var definition = definitions.FirstOrDefault(d => d.Contains("ApprovalStatus", StringComparison.OrdinalIgnoreCase));
            if (definition is null) return null;

            var values = Regex.Matches(definition, @"N?'([^']*)'")
                .Select(m => m.Groups[1].Value)
                .Where(v => v.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return values.Count == 0 ? null : values;
        }
        catch (Exception)
        {
            // Not SQL Server, or no permission to read the constraint: the facade uses safe default values.
            return null;
        }
    }

    public async Task MarkAiDraftNotesAsync(long consultationId, IReadOnlyCollection<string> noteTypes, string approvedByUserId, DateTime approvedAt)
    {
        var notes = await _context.Set<ClinicalNote>()
            .Where(n => n.ConsultationId == consultationId && n.ApprovalStatus == ClinicalNoteStatus.Draft && noteTypes.Contains(n.NoteType))
            .ToListAsync();

        foreach (var note in notes)
        {
            note.IsAiDraft = true;
            note.ApprovedByUserId = approvedByUserId;
            note.ApprovedAt = approvedAt;
        }

        await _context.SaveChangesAsync();
    }

    // ---------------- helpers ----------------

    private IQueryable<AIInteractionLog> Filter(AiLogQuery q)
    {
        var logs = _context.Set<AIInteractionLog>().AsNoTracking()
            .Where(l => l.CreatedAt >= q.Start && l.CreatedAt < q.End);

        if (!string.IsNullOrWhiteSpace(q.Purpose)) logs = logs.Where(l => l.Purpose == q.Purpose);
        if (!string.IsNullOrWhiteSpace(q.Status)) logs = logs.Where(l => l.ApprovalStatus == q.Status);
        if (!string.IsNullOrWhiteSpace(q.Role)) logs = logs.Where(l => l.UserRole == q.Role);
        if (q.ConsultationId.HasValue) logs = logs.Where(l => l.ConsultationId == q.ConsultationId);

        if (!string.IsNullOrWhiteSpace(q.User))
        {
            var text = q.User.Trim();
            var userIds = _context.Users
                .Where(u => u.FullName.Contains(text) || (u.Email != null && u.Email.Contains(text)))
                .Select(u => u.Id);

            logs = logs.Where(l => l.UserId != null && userIds.Contains(l.UserId));
        }

        return logs;
    }

    private IQueryable<AiLogRow> Rows(IQueryable<AIInteractionLog> logs)
        => from l in logs
           join u in _context.Users on l.UserId equals u.Id into users
           from u in users.DefaultIfEmpty()
           join a in _context.Users on l.ApprovedByUserId equals a.Id into approvers
           from a in approvers.DefaultIfEmpty()
           select new AiLogRow
           {
               Log = l,
               UserName = u != null ? u.FullName : null,
               UserEmail = u != null ? u.Email : null,
               ApprovedByName = a != null ? a.FullName : null
           };
}
