using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Admin / Branch Manager data assistant (Task 16, FR-71 to FR-73). URL: /admin/ai-assistant
/// Answers questions with numbers from the Reports module. A Branch Manager only gets their own branches.
/// </summary>
[Authorize(Roles = AppRoles.AiDataAssistant)]
[Route(UrlRewrite.AdminUrl.AiAssistant)]
public class AiAssistantController : Controller
{
    private readonly IAiAssistantFacade _aiFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    private static readonly List<string> Examples = new()
    {
        "How many appointments today?",
        "What is the no-show rate this month?",
        "Revenue and collection last month",
        "Top departments this week",
        "Compare branches this month",
        "Busiest hours last 30 days",
        "Patient feedback rating this year"
    };

    public AiAssistantController(IAiAssistantFacade aiFacade, UserManager<ApplicationUser> userManager)
    {
        _aiFacade = aiFacade;
        _userManager = userManager;
    }

    // GET /admin/ai-assistant
    [HttpGet("")]
    public async Task<IActionResult> Index(string? q)
        => View(await BuildAsync(null, q, null));

    // POST /admin/ai-assistant
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(string? question, bool ask = true)
    {
        var reply = await _aiFacade.AskDataAsync(UserId(), User.IsInRole(AppRoles.SystemAdministrator), question);

        return reply.Success
            ? View(await BuildAsync(reply, null, null))
            : View(await BuildAsync(null, question, reply.Error));
    }

    private async Task<AiChatViewModel> BuildAsync(Facade.Models.AiReply? latest, string? question, string? error)
    {
        var chat = await _aiFacade.GetTodayChatAsync(UserId(), AiAudience.Admin);
        if (latest is not null) chat = chat.Where(c => c.LogId != latest.LogId).ToList();

        return new AiChatViewModel
        {
            Status = await _aiFacade.GetStatusAsync(AiAudience.Admin, UserId()),
            Chat = chat,
            Latest = latest,
            Question = question,
            Error = error,
            Examples = Examples,
            Disclaimer = AiRules.AdminDisclaimer
        };
    }

    private string UserId() => _userManager.GetUserId(User)!;
}
