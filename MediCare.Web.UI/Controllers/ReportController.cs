using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Reports & Analytics (Task 13, FR-56, FR-57, FR-60, BR-29).
/// URL: /admin/reports
/// System Administrator: all branches. Branch Manager: only the branches given to them (UserBranch).
/// </summary>
[Authorize(Roles = AppRoles.ReportViewer)]
[Route(UrlRewrite.AdminUrl.Reports)]
public class ReportController : Controller
{
    private readonly IReportFacade _reportFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReportController(IReportFacade reportFacade, UserManager<ApplicationUser> userManager)
    {
        _reportFacade = reportFacade;
        _userManager = userManager;
    }

    // GET /admin/reports?From=2026-11-01&To=2026-11-30&BranchId=1&DepartmentId=2&DoctorId=3
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] ReportFilter? filter)
    {
        var scope = await ScopeAsync();
        var model = await _reportFacade.GetDashboardAsync(_reportFacade.Normalize(filter, scope), scope);
        return View(model);
    }

    // GET /admin/reports/feedback?Rating=1&Category=WaitingTime
    [HttpGet("feedback")]
    public async Task<IActionResult> Feedback([FromQuery] ReportFilter? filter)
    {
        var scope = await ScopeAsync();
        ViewBag.HasAnyBranch = scope.HasAnyBranch;
        var model = await _reportFacade.GetFeedbackReportAsync(_reportFacade.Normalize(filter, scope), scope);
        return View(model);
    }

    // GET /admin/reports/export?report=branch&format=pdf&From=...&To=...
    [HttpGet("export")]
    public async Task<IActionResult> Export(string report, string format, [FromQuery] ReportFilter? filter)
    {
        format = (format ?? "").ToLowerInvariant();
        report = (report ?? "").ToLowerInvariant();

        if (format != ExportFormat.Csv && format != ExportFormat.Pdf)
        {
            return BadRequest("Unknown format. Use csv or pdf.");
        }

        var scope = await ScopeAsync();
        var normalized = _reportFacade.Normalize(filter, scope);
        var table = await _reportFacade.BuildTableAsync(report, normalized, scope);

        if (table is null)
        {
            TempData["ErrorMessage"] = scope.HasAnyBranch
                ? "Unknown report."
                : "No branch is given to you yet. Ask the System Administrator.";
            return RedirectToAction(nameof(Index));
        }

        var userId = _userManager.GetUserId(User)!;
        await _reportFacade.LogExportAsync(userId, report, format, normalized, table.Rows.Count,
            HttpContext.Connection.RemoteIpAddress?.ToString());

        return format == ExportFormat.Csv
            ? File(_reportFacade.ToCsv(table), "text/csv; charset=utf-8", table.FileName + ".csv")
            : File(_reportFacade.ToPdf(table, User.Identity?.Name ?? "user"), "application/pdf", table.FileName + ".pdf");
    }

    // ---------------- Branch Manager branches (System Administrator) ----------------

    // GET /admin/reports/branch-access
    [HttpGet("branch-access")]
    [Authorize(Roles = AppRoles.ReportAdmin)]
    public async Task<IActionResult> BranchAccess()
    {
        var managers = await _userManager.GetUsersInRoleAsync(AppRoles.BranchManager);
        ViewBag.Branches = await _reportFacade.GetAllBranchesAsync();
        return View(await _reportFacade.GetBranchAccessAsync(managers.ToList()));
    }

    // POST /admin/reports/branch-access/give
    [HttpPost("branch-access/give")]
    [Authorize(Roles = AppRoles.ReportAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GiveBranch(string userId, int branchId)
    {
        var manager = await _userManager.FindByIdAsync(userId ?? "");
        if (manager is null || !await _userManager.IsInRoleAsync(manager, AppRoles.BranchManager))
        {
            TempData["ErrorMessage"] = "Branch Manager not found.";
            return RedirectToAction(nameof(BranchAccess));
        }

        var result = await _reportFacade.GiveBranchAsync(manager.Id, branchId, _userManager.GetUserId(User)!,
            HttpContext.Connection.RemoteIpAddress?.ToString());

        if (result.Success) TempData["SuccessMessage"] = "Branch given. The manager now sees it in Reports.";
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(BranchAccess));
    }

    // POST /admin/reports/branch-access/remove
    [HttpPost("branch-access/remove")]
    [Authorize(Roles = AppRoles.ReportAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveBranch(string userId, int branchId)
    {
        var result = await _reportFacade.RemoveBranchAsync(userId ?? "", branchId, _userManager.GetUserId(User)!,
            HttpContext.Connection.RemoteIpAddress?.ToString());

        if (result.Success) TempData["SuccessMessage"] = "Branch removed from the manager.";
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(BranchAccess));
    }

    private Task<ReportScope> ScopeAsync()
        => _reportFacade.GetScopeAsync(_userManager.GetUserId(User)!, User.IsInRole(AppRoles.SystemAdministrator));
}
