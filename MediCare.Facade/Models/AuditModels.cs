namespace MediCare.Facade.Models;

/// <summary>
/// What the user picked on the audit log screen (Task 14). Dates are whole days (To is included).
/// </summary>
public class AuditFilter
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    // Free text: action, table, record id, IP, changed values.
    public string? Q { get; set; }

    // User name / email (or "System").
    public string? User { get; set; }

    public string? Module { get; set; }
    public string? Action { get; set; }
    public string? Entity { get; set; }
    public string? EntityId { get; set; }
    public int Page { get; set; } = 1;
}

/// <summary>
/// Who can see what. System Administrator: everything. Branch Manager: rows of their branches
/// (done by their branch's staff / doctors, or about a record of their branch) and their own rows.
/// </summary>
public class AuditScope
{
    public bool All { get; set; }
    public List<int> BranchIds { get; set; } = new();
    public List<string> UserIds { get; set; } = new();
    public List<string> BranchNames { get; set; } = new();

    public bool HasAnyBranch => All || BranchIds.Count > 0;
}

public class AuditEntry
{
    public long AuditLogId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? UserId { get; set; }
    public string UserDisplay { get; set; } = string.Empty;
    public string? UserEmail { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string Module { get; set; } = string.Empty;
    public string? IPAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? BranchName { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public List<AuditChange> Changes { get; set; } = new();
}

/// <summary>One field: value before and after (null = not set / not given).</summary>
public class AuditChange
{
    public string Field { get; set; } = string.Empty;
    public string? Old { get; set; }
    public string? New { get; set; }
    public bool Changed => Old != New;
}

public class AuditListModel
{
    public AuditFilter Filter { get; set; } = new();
    public List<AuditEntry> Items { get; set; } = new();
    public int Total { get; set; }
    public int PageCount { get; set; }
    public List<string> Actions { get; set; } = new();
    public List<string> Modules { get; set; } = new();
    public AuditScope Scope { get; set; } = new();
}
