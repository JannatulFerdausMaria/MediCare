using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Task 19: one dashboard per staff role.
/// /staff/dashboard sends the user to their own role's dashboard.
/// Each dashboard is locked to its role, so typing another role's URL shows Access Denied.
/// </summary>
[Authorize(Roles = AppRoles.Staff)]
[Route(UrlRewrite.StaffUrl.Dashboard)]
public class StaffDashboardController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRoleDashboardFacade _dashboard;

    public StaffDashboardController(UserManager<ApplicationUser> userManager, IRoleDashboardFacade dashboard)
    {
        _userManager = userManager;
        _dashboard = dashboard;
    }

    // GET /staff/dashboard
    [HttpGet("")]
    public IActionResult Index()
    {
        var roles = new[] { AppRoles.BranchManager, AppRoles.Doctor, AppRoles.Nurse, AppRoles.Receptionist, AppRoles.Accountant }
            .Where(User.IsInRole);

        return AppRoles.PrimaryRole(roles) switch
        {
            AppRoles.BranchManager => RedirectToAction(nameof(Branch)),
            AppRoles.Doctor => RedirectToAction(nameof(Doctor)),
            AppRoles.Nurse => RedirectToAction(nameof(Nurse)),
            AppRoles.Receptionist => RedirectToAction(nameof(Reception)),
            AppRoles.Accountant => RedirectToAction(nameof(Accounts)),
            _ => Forbid()
        };
    }

    // GET /staff/dashboard/doctor
    [HttpGet(UrlRewrite.StaffUrl.DoctorDashboard)]
    [Authorize(Roles = AppRoles.DashboardDoctor)]
    public async Task<IActionResult> Doctor() => View(await _dashboard.GetDoctorAsync(Me()));

    // GET /staff/dashboard/nurse
    [HttpGet(UrlRewrite.StaffUrl.NurseDashboard)]
    [Authorize(Roles = AppRoles.DashboardNurse)]
    public async Task<IActionResult> Nurse() => View(await _dashboard.GetNurseAsync(Me()));

    // GET /staff/dashboard/reception
    [HttpGet(UrlRewrite.StaffUrl.ReceptionDashboard)]
    [Authorize(Roles = AppRoles.DashboardReception)]
    public async Task<IActionResult> Reception() => View(await _dashboard.GetReceptionAsync(Me()));

    // GET /staff/dashboard/accounts
    [HttpGet(UrlRewrite.StaffUrl.AccountsDashboard)]
    [Authorize(Roles = AppRoles.DashboardAccounts)]
    public async Task<IActionResult> Accounts() => View(await _dashboard.GetAccountsAsync(Me()));

    // GET /staff/dashboard/branch
    [HttpGet(UrlRewrite.StaffUrl.BranchDashboard)]
    [Authorize(Roles = AppRoles.DashboardBranch)]
    public async Task<IActionResult> Branch() => View(await _dashboard.GetBranchAsync(Me()));

    private string Me() => _userManager.GetUserId(User)!;
}
