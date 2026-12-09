using System.Security.Claims;
using MediCare.DataAccess.Interface;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Gives the audit log the signed-in user, IP address and browser of the current web request (Task 14).
/// Outside a web request (background jobs) there is no user: the row shows "System".
/// </summary>
public sealed class HttpAuditUserProvider : IAuditUserProvider
{
    private readonly IHttpContextAccessor _accessor;

    public HttpAuditUserProvider(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public AuditActor GetCurrent()
    {
        var http = _accessor.HttpContext;
        if (http is null) return AuditActor.System;

        var userId = http.User.Identity?.IsAuthenticated == true
            ? http.User.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;

        return new AuditActor(userId, IpOf(http), UserAgentOf(http));
    }

    public static string? IpOf(HttpContext http) => http.Connection.RemoteIpAddress?.ToString();

    public static string? UserAgentOf(HttpContext http)
    {
        var agent = http.Request.Headers.UserAgent.ToString();
        return string.IsNullOrWhiteSpace(agent) ? null : agent.Length > 500 ? agent[..500] : agent;
    }
}
