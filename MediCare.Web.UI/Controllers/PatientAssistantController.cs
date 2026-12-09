using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient Health Assistant (Task 16, FR-61 to FR-65). URL: /patient/assistant
/// Which department for a problem (never a diagnosis), emergency words, booking / payment help,
/// own appointments and prescriptions in plain words. Every question is written to AIInteractionLog.
/// </summary>
[Authorize(Roles = AppRoles.Patient)]
[Route(UrlRewrite.PatientUrl.Assistant)]
public class PatientAssistantController : Controller
{
    private readonly IAiAssistantFacade _aiFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    private static readonly List<string> Examples = new()
    {
        "I have skin rash and itching. Which doctor should I see?",
        "When is my next appointment?",
        "How do I take my medicines?",
        "How can I cancel my appointment?",
        "Where are your branches?",
        "How can I pay my bill?"
    };

    public PatientAssistantController(IAiAssistantFacade aiFacade, IPatientFacade patientFacade, UserManager<ApplicationUser> userManager)
    {
        _aiFacade = aiFacade;
        _patientFacade = patientFacade;
        _userManager = userManager;
    }

    // GET /patient/assistant
    [HttpGet("")]
    public async Task<IActionResult> Index(string? q)
        => View(await BuildAsync(null, q, null));

    // POST /patient/assistant
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(string? question, bool ask = true)
    {
        var patient = await CurrentPatientAsync();
        var reply = await _aiFacade.AskPatientAsync(UserId(), patient?.PatientId, question);

        return reply.Success
            ? View(await BuildAsync(reply, null, null))
            : View(await BuildAsync(null, question, reply.Error));
    }

    private async Task<AiChatViewModel> BuildAsync(Facade.Models.AiReply? latest, string? question, string? error)
    {
        var chat = await _aiFacade.GetTodayChatAsync(UserId(), AiAudience.Patient);

        // The newest answer is shown with its links, so it is not repeated in the history list.
        if (latest is not null) chat = chat.Where(c => c.LogId != latest.LogId).ToList();

        return new AiChatViewModel
        {
            Status = await _aiFacade.GetStatusAsync(AiAudience.Patient, UserId()),
            Chat = chat,
            Latest = latest,
            Question = question,
            Error = error,
            Examples = Examples,
            Disclaimer = AiRules.PatientDisclaimer
        };
    }

    private string UserId() => _userManager.GetUserId(User)!;

    private async Task<Patient?> CurrentPatientAsync()
    {
        var userId = UserId();
        return (await _patientFacade.GetAllAsync()).FirstOrDefault(p => p.UserId == userId && p.IsActive);
    }
}
