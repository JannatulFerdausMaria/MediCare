namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

/// <summary>
/// Audit &amp; Compliance (Task 14, FR-58).
/// The audit log is append-only: there is no update or delete here on purpose.
/// Create / update / deactivate / status changes are written automatically by AuditSaveChangesInterceptor.
/// </summary>
public interface IAuditLogFacade
{
    Task<AuditLog?> GetByIdAsync(long auditLogId);
    Task<IEnumerable<AuditLog>> GetAllAsync();
    Task AddAsync(AuditLog entity);

    // Writes one row now (login, logout, export ...). userId null = System / anonymous.
    Task LogAsync(string? userId, string action, string entityName, string? entityId, object? newValues,
                  string? ipAddress, string? userAgent);

    // Fills default dates (last 7 days), keeps the range within 366 days.
    AuditFilter Normalize(AuditFilter? filter);

    Task<AuditScope> GetScopeAsync(string userId, bool isAdministrator);

    Task<AuditListModel> SearchAsync(AuditFilter filter, AuditScope scope);

    // Null when not found or outside the user's scope.
    Task<AuditEntry?> GetEntryAsync(long auditLogId, AuditScope scope);

    // CSV export of the filtered list (max AuditRules.MaxExportRows rows).
    Task<ReportTable> BuildExportAsync(AuditFilter filter, AuditScope scope);

    byte[] ToCsv(ReportTable table);
}
