using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// System Configuration (Task 15, FR-59): policies, limits and feature switches (SystemSetting table).
/// URL: /admin/settings
/// System Administrator: view, change, reset. Branch Manager: view only (settings are for the whole hospital).
/// Every change is written to AuditLog (SystemSettingCreated / SystemSettingUpdated) by the Task 14 interceptor.
/// </summary>
[Authorize(Roles = AppRoles.SettingsViewer)]
[Route(UrlRewrite.AdminUrl.Settings)]
public class SystemSettingController : Controller
{
    private readonly ISystemSettingFacade _settingFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public SystemSettingController(ISystemSettingFacade settingFacade, UserManager<ApplicationUser> userManager)
    {
        _settingFacade = settingFacade;
        _userManager = userManager;
    }

    // GET /admin/settings?category=Appointments
    [HttpGet("")]
    public async Task<IActionResult> Index(string? category)
    {
        var items = await _settingFacade.GetItemsAsync();
        var selected = SettingCategory.All.Contains(category) ? category : null;

        return View(new SystemSettingListViewModel
        {
            Items = selected is null ? items : items.Where(i => i.Category == selected).ToList(),
            History = await _settingFacade.GetHistoryAsync(null, SettingRules.HistoryRows),
            CanEdit = CanEdit,
            Category = selected
        });
    }

    // GET /admin/settings/edit?key=Appointment.HoldMinutes
    [HttpGet("edit")]
    [Authorize(Roles = AppRoles.SettingsAdmin)]
    public async Task<IActionResult> Edit(string? key)
    {
        var item = await _settingFacade.GetItemAsync(key ?? "");

        if (item is null)
        {
            return NotFound();
        }

        if (!item.CanEdit)
        {
            TempData["ErrorMessage"] = "This setting is encrypted and cannot be changed on this screen.";
            return RedirectToAction(nameof(Index));
        }

        return View(new SystemSettingEditViewModel
        {
            Item = item,
            Value = item.Value,
            IsActive = !item.HasRow || item.IsActive,
            History = await _settingFacade.GetHistoryAsync(item.Key, SettingRules.HistoryRows)
        });
    }

    // POST /admin/settings/edit
    [HttpPost("edit")]
    [Authorize(Roles = AppRoles.SettingsAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string? key, string? value, bool isActive, string? returnTo)
    {
        var item = await _settingFacade.GetItemAsync(key ?? "");

        if (item is null)
        {
            return NotFound();
        }

        var result = await _settingFacade.SaveAsync(item.Key, value, isActive, UserId());

        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;

            return returnTo == "list"
                ? RedirectToAction(nameof(Index), new { category = item.Category })
                : RedirectToAction(nameof(Edit), new { key = item.Key });
        }

        if (returnTo == "list")
        {
            TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Index), new { category = item.Category });
        }

        return View(new SystemSettingEditViewModel
        {
            Item = item,
            Value = value,
            IsActive = isActive,
            Error = result.Message,
            History = await _settingFacade.GetHistoryAsync(item.Key, SettingRules.HistoryRows)
        });
    }

    // POST /admin/settings/reset
    [HttpPost("reset")]
    [Authorize(Roles = AppRoles.SettingsAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset(string? key)
    {
        var result = await _settingFacade.ResetAsync(key ?? "", UserId());
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Edit), new { key });
    }

    // ---------------- Helpers ----------------

    private bool CanEdit => User.IsInRole(AppRoles.SystemAdministrator);

    private string UserId() => _userManager.GetUserId(User)!;
}
