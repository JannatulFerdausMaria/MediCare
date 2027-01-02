using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Chat box on every page (Task 28). POST /chat/ask returns JSON for wwwroot/js/chatbox.js.
/// Open to everyone: it gives only general information. Spam is stopped by ChatBoxLimiter.
/// </summary>
[AllowAnonymous]
[Route(UrlRewrite.PublicUrl.ChatBox)]
public class ChatBoxController : Controller
{
    private readonly IAiAssistantFacade _aiFacade;
    private readonly ChatBoxLimiter _limiter;

    public ChatBoxController(IAiAssistantFacade aiFacade, ChatBoxLimiter limiter)
    {
        _aiFacade = aiFacade;
        _limiter = limiter;
    }

    // POST /chat/ask
    [HttpPost("ask")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(string? question, List<string>? previous)
    {
        var userId = User.Identity?.IsAuthenticated == true ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        var key = userId ?? "ip:" + HttpContext.Connection.RemoteIpAddress;

        if (!_limiter.TryTake(key))
        {
            return Json(new { ok = false, error = $"Too many questions. Please wait {ChatBoxRules.WindowMinutes} minutes and try again." });
        }

        var reply = await _aiFacade.AskChatBoxAsync(new ChatBoxQuestion
        {
            Text = question,
            Previous = (previous ?? new()).TakeLast(ChatBoxRules.MaxPreviousQuestions).ToList(),
            UserId = userId,
            Role = CurrentRole()
        });

        if (!reply.Success) return Json(new { ok = false, error = reply.Error });

        return Json(new
        {
            ok = true,
            answer = reply.Answer,
            emergency = reply.IsEmergency,
            links = reply.Links.Select(l => new { label = l.Label, url = l.Url })
        });
    }

    private string CurrentRole() => ChatBoxLimiter.RoleOf(User);
}
