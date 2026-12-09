using MediCare.Entities;

namespace MediCare.DataAccess.Models;

/// <summary>
/// Filter for the audit log search (Task 14). Dates are whole days: From 00:00 up to the end of To.
/// Scope = null means everything (System Administrator).
/// </summary>
public class AuditQuery
{
    public long? AuditLogId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string? Text { get; set; }
    public string? User { get; set; }
    public string? Action { get; set; }
    public IReadOnlyCollection<string>? EntityNames { get; set; }
    public string? EntityId { get; set; }
    public AuditScopeQuery? Scope { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; } = 50;

    public DateTime Start => From.Date;
    public DateTime End => To.Date.AddDays(1);   // exclusive
}

/// <summary>
/// Branch Manager scope: rows done by people of these branches, or rows that belong to these branches.
/// </summary>
public class AuditScopeQuery
{
    public IReadOnlyCollection<int> BranchIds { get; set; } = Array.Empty<int>();
    public IReadOnlyCollection<string> UserIds { get; set; } = Array.Empty<string>();
}

/// <summary>One audit row with the name / email of the user (no tracking).</summary>
public class AuditRow
{
    public AuditLog Log { get; set; } = null!;
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
}
