using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// AI usage log (Task 16, FR-74, FR-75). URL: /admin/ai-log
/// Every AI request: who, role, when, purpose, masked question, which provider, answer / draft, approval status.
/// System Administrator only (rows can hold patient questions).
/// </summary>
[Authorize(Roles = AppRoles.AiLogViewer)]
[Route(UrlRewrite.AdminUrl.AiLog)]
public class AiLogController : Controller
{
    private readonly IAiAssistantFacade _aiFacade;

    public AiLogController(IAiAssistantFacade aiFacade)
    {
        _aiFacade = aiFacade;
    }

    // GET /admin/ai-log?From=2026-12-01&To=2026-12-08&Purpose=DoctorNoteDraft&Status=Pending&User=rahim&Page=1
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] AiLogFilter filter)
        => View(await _aiFacade.SearchLogAsync(filter));

    // GET /admin/ai-log/15
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        var item = await _aiFacade.GetLogAsync(id);
        return item is null ? NotFound() : View(item);
    }
}
