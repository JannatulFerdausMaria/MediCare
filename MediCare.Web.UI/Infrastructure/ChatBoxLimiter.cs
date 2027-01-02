using System.Security.Claims;
using MediCare.Framework;
using Microsoft.Extensions.Caching.Memory;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Stops spam in the chat box (Task 28): each user, or each IP address when not logged in,
/// can ask ChatBoxRules.MaxQuestionsPerWindow questions in ChatBoxRules.WindowMinutes minutes.
/// </summary>
public class ChatBoxLimiter
{
    private sealed class Counter { public int Used; }

    private readonly IMemoryCache _cache;

    public ChatBoxLimiter(IMemoryCache cache)
    {
        _cache = cache;
    }

    public bool TryTake(string key)
    {
        var counter = _cache.GetOrCreate("chatbox:" + key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(ChatBoxRules.WindowMinutes);
            return new Counter();
        })!;

        return Interlocked.Increment(ref counter.Used) <= ChatBoxRules.MaxQuestionsPerWindow;
    }

    // The role the answers are written for. Nobody logged in = Visitor.
    public static string RoleOf(ClaimsPrincipal user)
        => user.Identity?.IsAuthenticated != true
            ? ChatBoxRules.VisitorRole
            : AppRoles.DashboardPriority.FirstOrDefault(user.IsInRole) ?? AppRoles.Patient;
}
