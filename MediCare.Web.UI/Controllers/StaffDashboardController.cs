using MediCare.Entities;
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Landing page for staff users (Branch Manager, Doctor, Receptionist, Nurse).
/// Role-specific widgets will be added here as each module is implemented.
/// </summary>
[Authorize(Roles = AppRoles.Staff)]
[Route(UrlRewrite.StaffUrl.Dashboard)]
public class StaffDashboardController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public StaffDashboardController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null || !user.IsActive)
            return Forbid();

        var roles = await _userManager.GetRolesAsync(user);

        ViewData["FullName"] = user.FullName;
        ViewData["Roles"] = roles
            .Select(AppRoles.DisplayName)
            .ToList();

        return View();
    }
}
