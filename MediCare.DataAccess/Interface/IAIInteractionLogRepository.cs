using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.DataAccess.Models;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IAIInteractionLogRepository
{
    Task<AIInteractionLog?> GetByIdAsync(long aIInteractionLogId);
    Task<IEnumerable<AIInteractionLog>> GetAllAsync();
    Task AddAsync(AIInteractionLog entity);
    Task UpdateAsync(AIInteractionLog entity);
    Task DeleteAsync(long aIInteractionLogId);

    // ---- MediCare AI Assistant (Task 16) ----

    // Adds rows (saved by SaveAsync).
    void Add(AIInteractionLog log);
    void Add(AuditLog auditLog);
    Task SaveAsync();

    // Tracked row, for approve / reject.
    Task<AIInteractionLog?> GetForUpdateAsync(long aIInteractionLogId);

    // How many AI requests this user made since 'since' (daily limit).
    Task<int> CountSinceAsync(string userId, DateTime since);

    // The user's latest requests of these purposes (chat history on the screen), newest first.
    Task<List<AIInteractionLog>> GetRecentAsync(string userId, IReadOnlyCollection<string> purposes, DateTime since, int take);

    // Drafts of one consultation (newest first). status = null: all.
    Task<List<AIInteractionLog>> GetForConsultationAsync(long consultationId, string purpose, string? status);

    // AI usage log screen.
    Task<(List<AiLogRow> Rows, int Total)> SearchAsync(AiLogQuery query);
    Task<AiLogRow?> GetRowAsync(long aIInteractionLogId);
    Task<List<AiCountRow>> CountByAsync(AiLogQuery query, string groupBy);

    // Values allowed by the database CHECK constraint on AIInteractionLog.ApprovalStatus (read from SQL Server).
    // Null = could not be read (no constraint / no permission / not SQL Server).
    Task<List<string>?> GetAllowedApprovalStatusesAsync();

    // After an approved AI draft is saved as clinical notes: marks those draft notes as AI-made and approved by the doctor.
    Task MarkAiDraftNotesAsync(long consultationId, IReadOnlyCollection<string> noteTypes, string approvedByUserId, DateTime approvedAt);
}
