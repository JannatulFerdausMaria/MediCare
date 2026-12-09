namespace MediCare.DataAccess.Interface;

/// <summary>
/// Who is doing the change (Task 14). The web project gives the signed-in user, IP and browser.
/// A background job has no user: UserId is null and the audit log shows "System".
/// </summary>
public interface IAuditUserProvider
{
    AuditActor GetCurrent();
}

public sealed record AuditActor(string? UserId, string? IpAddress, string? UserAgent)
{
    public static readonly AuditActor System = new(null, null, null);
}
