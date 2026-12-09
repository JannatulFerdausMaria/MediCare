using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Audit &amp; Compliance (Task 14, FR-58). URL: /admin/audit-log
/// Read-only: nobody can edit or delete an audit row from the app.
/// System Administrator: every row. Branch Manager: rows of their branches (UserBranch) and their own rows.
/// </summary>
[Authorize(Roles = AppRoles.AuditViewer)]
[Route(UrlRewrite.AdminUrl.AuditLog)]
public class AuditLogController : Controller
{
    private readonly IAuditLogFacade _auditFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuditLogController(IAuditLogFacade auditFacade, UserManager<ApplicationUser> userManager)
    {
        _auditFacade = auditFacade;
        _userManager = userManager;
    }

    // GET /admin/audit-log?From=2026-12-01&To=2026-12-07&Q=...&User=...&Module=...&Action=...&Page=2
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] AuditFilter? filter)
    {
        var scope = await ScopeAsync();
        var model = await _auditFacade.SearchAsync(_auditFacade.Normalize(filter), scope);
        return View(model);
    }

    // GET /admin/audit-log/15
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        var entry = await _auditFacade.GetEntryAsync(id, await ScopeAsync());
        return entry is null ? NotFound() : View(entry);
    }

    // GET /admin/audit-log/export?From=...&To=...  (CSV, same filter as the screen)
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] AuditFilter? filter)
    {
        var scope = await ScopeAsync();
        var normalized = _auditFacade.Normalize(filter);
        var table = await _auditFacade.BuildExportAsync(normalized, scope);

        // The export itself is written to the audit log too.
        await _auditFacade.LogAsync(_userManager.GetUserId(User), AuditAction.AuditExported, "AuditLog", null,
            new
            {
                Format = "csv",
                From = normalized.From?.ToString("yyyy-MM-dd"),
                To = normalized.To?.ToString("yyyy-MM-dd"),
                normalized.Q,
                normalized.User,
                normalized.Module,
                normalized.Action,
                normalized.Entity,
                normalized.EntityId,
                Rows = table.Rows.Count
            },
            HttpAuditUserProvider.IpOf(HttpContext), HttpAuditUserProvider.UserAgentOf(HttpContext));

        return File(_auditFacade.ToCsv(table), "text/csv; charset=utf-8", table.FileName + ".csv");
    }

    private Task<AuditScope> ScopeAsync()
        => _auditFacade.GetScopeAsync(_userManager.GetUserId(User)!, User.IsInRole(AppRoles.SystemAdministrator));
}
