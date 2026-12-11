using MediCare.DataAccess;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.UI.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly IAuditLogFacade _audit;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IAuditLogFacade audit)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _audit = audit;
    }

    // Display the login page.
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        // An already signed-in user does not need the login page.
        if (User.Identity?.IsAuthenticated == true)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser != null && currentUser.IsActive)
                return await RedirectToRoleDashboardAsync(currentUser);
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // Authenticate the user.
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null || !user.IsActive)
        {
            // Task 14: unknown email or inactive account. The password is never written.
            await AuditAsync(user?.Id, user == null ? AuditAction.LoginFailed : AuditAction.LoginBlocked,
                user?.Id, new { model.Email, Reason = user == null ? "Unknown email" : "Account is inactive" });

            ModelState.AddModelError(
                string.Empty, "Invalid email or password.");

            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await AuditAsync(user.Id, AuditAction.Login, user.Id, new { model.Email, model.RememberMe });

            if (!string.IsNullOrWhiteSpace(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // The role comes from the Identity account, not from the login form.
            return await RedirectToRoleDashboardAsync(user);
        }

        await AuditAsync(user.Id, result.IsLockedOut ? AuditAction.LoginLockedOut : AuditAction.LoginFailed, user.Id,
            new
            {
                model.Email,
                Reason = result.IsLockedOut ? "Account locked" : result.IsNotAllowed ? "Sign-in not allowed" : "Wrong password",
                FailedAttempts = await _userManager.GetAccessFailedCountAsync(user)
            });

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Your account is temporarily locked. Please try again later.");
        }
        else
        {
            ModelState.AddModelError(
                string.Empty, "Invalid email or password.");
        }

        return View(model);
    }

    // Display the registration page.
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // Register a new patient.
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        if (await _userManager.FindByEmailAsync(model.Email) != null)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "This email address is already registered.");

            return View(model);
        }

        // Keep user, role, and patient creation in one transaction.
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = model.Email,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            FullName = model.FullName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(
            user, model.Password);

        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(
                    string.Empty, error.Description);
            }

            return View(model);
        }

        // Public registration always receives the Patient role.
        var roleResult = await _userManager.AddToRoleAsync(
            user, AppRoles.Patient);

        if (!roleResult.Succeeded)
        {
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(
                    string.Empty, error.Description);
            }

            await transaction.RollbackAsync();
            return View(model);
        }

        var patient = new Patient
        {
            PatientNo = "PAT" + Guid.NewGuid().ToString("N")[..12].ToUpper(),
            UserId = user.Id,
            FullName = model.FullName,
            Gender = model.Gender,
            Phone = model.PhoneNumber,
            Email = model.Email,
            DateOfBirth = model.DateOfBirth,
            Address = model.Address,
            City = model.City,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        await AuditAsync(user.Id, AuditAction.Registered, patient.PatientId.ToString(),
            new { patient.PatientNo, patient.FullName, model.Email, Source = "Public registration" }, nameof(Patient));

        // Came from the public website (a doctor/time was picked): sign in and
        // continue the booking straight away.
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            await _signInManager.SignInAsync(user, isPersistent: false);
            TempData["SuccessMessage"] = "Registration successful. Now confirm your booking.";
            return Redirect(returnUrl);
        }

        TempData["SuccessMessage"] =
            "Registration successful. Please log in.";

        return RedirectToAction(nameof(Login));
    }

    // Sign out the authenticated user.
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userId = _userManager.GetUserId(User);
        await AuditAsync(userId, AuditAction.Logout, userId, new { User.Identity?.Name });

        await _signInManager.SignOutAsync();

        return RedirectToAction(nameof(Login));
    }

    // Send a signed-in user to their own dashboard (used by the Access Denied page).
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> RedirectToDashboard()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null || !user.IsActive)
            return RedirectToAction(nameof(Login));

        return await RedirectToRoleDashboardAsync(user);
    }

    // Shown when a signed-in user opens a page their role cannot access.
    // Identity redirects here automatically (default path /Account/AccessDenied).
    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // Decide the dashboard from the user's assigned roles (Task 19: one dashboard per role).
    // Priority when a user has more than one role: Super Admin > Branch Manager > Doctor > Nurse
    // > Receptionist > Accountant > Patient (AppRoles.DashboardPriority).
    private async Task<IActionResult> RedirectToRoleDashboardAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);

        switch (AppRoles.PrimaryRole(roles))
        {
            case AppRoles.SystemAdministrator:
                return RedirectToAction("Index", "Dashboard");
            case AppRoles.BranchManager:
                return RedirectToAction("Branch", "StaffDashboard");
            case AppRoles.Doctor:
                return RedirectToAction("Doctor", "StaffDashboard");
            case AppRoles.Nurse:
                return RedirectToAction("Nurse", "StaffDashboard");
            case AppRoles.Receptionist:
                return RedirectToAction("Reception", "StaffDashboard");
            case AppRoles.Accountant:
                return RedirectToAction("Accounts", "StaffDashboard");
            case AppRoles.Patient:
                return RedirectToAction("Index", "PatientDashboard");
        }

        // A user without any role should not stay signed in.
        await _signInManager.SignOutAsync();
        TempData["ErrorMessage"] = "Your account has no role assigned. Please contact the administrator.";
        return RedirectToAction(nameof(Login));
    }

    // Task 14: login / logout / register rows in AuditLog. A failure here never blocks the login.
    private async Task AuditAsync(string? userId, string action, string? entityId, object values, string entityName = "Account")
    {
        try
        {
            await _audit.LogAsync(userId, action, entityName, entityId, values,
                HttpAuditUserProvider.IpOf(HttpContext), HttpAuditUserProvider.UserAgentOf(HttpContext));
        }
        catch (Exception)
        {
            // The audit row is lost but the user can still sign in / out.
        }
    }
}
