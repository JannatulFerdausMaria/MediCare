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
    private readonly AccountSecurityHelper _security;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IAuditLogFacade audit,
        AccountSecurityHelper security)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _audit = audit;
        _security = security;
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

            // Task 20: temporary password from the Super Admin -> choose an own password first.
            if (await HasMustChangeClaimAsync(user))
            {
                TempData["InfoMessage"] = "Please choose your own password before you continue.";
                return RedirectToAction(nameof(ChangePassword));
            }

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

        // Task 20 (FR-01): send the "verify your email" link. Registration works even if the email fails;
        // the patient can ask for a new link from the dashboard.
        var verifySent = await SendVerificationAsync(user);
        var verifyText = verifySent
            ? " We sent a link to your email. Please open it to verify your email."
            : string.Empty;

        // Came from the public website (a doctor/time was picked): sign in and
        // continue the booking straight away.
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            await _signInManager.SignInAsync(user, isPersistent: false);
            TempData["SuccessMessage"] = "Registration successful. Now confirm your booking." + verifyText;
            return Redirect(returnUrl);
        }

        TempData["SuccessMessage"] =
            "Registration successful. Please log in." + verifyText;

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

    // =====================================================================
    // Task 20: Forgot password / Reset password / Change password / Verify email
    // =====================================================================

    // GET /Account/ForgotPassword
    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    // POST /Account/ForgotPassword
    // The answer is always the same, so nobody can find out which emails have an account.
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());

        if (user != null && user.IsActive)
        {
            var sent = await _security.SendPasswordResetAsync(user,
                code => Url.Action(nameof(ResetPassword), "Account", new { code }, Request.Scheme)!);

            if (sent)
                await AuditAsync(user.Id, AccountAudit.PasswordResetRequested, user.Id, new { user.Email });
        }
        else
        {
            await AuditAsync(user?.Id, AccountAudit.PasswordResetRequested, user?.Id,
                new { Email = model.Email.Trim(), Result = user == null ? "Unknown email (no email sent)" : "Inactive account (no email sent)" });
        }

        return RedirectToAction(nameof(ForgotPasswordSent));
    }

    // GET /Account/ForgotPasswordSent
    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPasswordSent()
    {
        return View();
    }

    // GET /Account/ResetPassword?code=...   (the link in the email)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResetPassword(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            TempData["ErrorMessage"] = "This reset link is not complete. Please ask for a new one.";
            return RedirectToAction(nameof(ForgotPassword));
        }

        return View(new ResetPasswordViewModel { Token = code });
    }

    // POST /Account/ResetPassword
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        var token = AccountSecurityHelper.Decode(model.Token);

        // Wrong email, inactive account or a broken link: one message for all (no hints).
        if (user == null || !user.IsActive || token == null)
        {
            ModelState.AddModelError(string.Empty, "This link is not valid for this email. Please ask for a new link.");
            return View(model);
        }

        var result = await _userManager.ResetPasswordAsync(user, token, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Code == "InvalidToken"
                    ? "This link is not valid any more (too old, already used, or for another email). Please ask for a new link."
                    : error.Description);
            }

            return View(model);
        }

        // A new password also unlocks the account. The link came by email, so the email is proven too.
        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
        await _security.ClearMustChangePasswordAsync(user);

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);
        }

        await AuditAsync(user.Id, AccountAudit.PasswordResetDone, user.Id, new { user.Email });

        TempData["SuccessMessage"] = "Your password is changed. Please log in with the new password.";
        return RedirectToAction(nameof(Login));
    }

    // GET /Account/ChangePassword   (any signed-in user)
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> ChangePassword()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));

        return View(new ChangePasswordViewModel { IsRequired = await HasMustChangeClaimAsync(user) });
    }

    // POST /Account/ChangePassword
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));

        model.IsRequired = await HasMustChangeClaimAsync(user);

        if (ModelState.IsValid && model.NewPassword == model.CurrentPassword)
            ModelState.AddModelError(nameof(model.NewPassword), "The new password must be different from the current one.");

        if (!ModelState.IsValid)
            return View(model);

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code == "PasswordMismatch" ? nameof(model.CurrentPassword) : string.Empty,
                    error.Code == "PasswordMismatch" ? "Current password is not correct." : error.Description);
            }

            return View(model);
        }

        await _security.ClearMustChangePasswordAsync(user);

        // New login cookie (without the "must change" mark). Other browsers are signed out within a minute.
        await _signInManager.RefreshSignInAsync(user);

        await AuditAsync(user.Id, AccountAudit.PasswordChanged, user.Id, new { user.Email, WasTemporary = model.IsRequired });

        TempData["SuccessMessage"] = "Your password is changed.";
        return await RedirectToRoleDashboardAsync(user);
    }

    // GET /Account/ConfirmEmail?userId=...&code=...   (the link in the email)
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? code)
    {
        var user = string.IsNullOrWhiteSpace(userId) ? null : await _userManager.FindByIdAsync(userId);
        var token = AccountSecurityHelper.Decode(code);

        if (user == null || token == null)
        {
            ViewData["Verified"] = false;
            return View();
        }

        if (user.EmailConfirmed)
        {
            ViewData["Verified"] = true;
            return View();
        }

        var result = await _userManager.ConfirmEmailAsync(user, token);
        ViewData["Verified"] = result.Succeeded;

        if (result.Succeeded)
            await AuditAsync(user.Id, AccountAudit.EmailVerified, user.Id, new { user.Email });

        return View();
    }

    // POST /Account/ResendVerification   (button on the patient dashboard)
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendVerification()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));

        if (user.EmailConfirmed)
        {
            TempData["SuccessMessage"] = "Your email is already verified.";
        }
        else if (await SendVerificationAsync(user))
        {
            TempData["SuccessMessage"] = $"We sent a new link to {user.Email}. Please open it.";
        }
        else
        {
            TempData["ErrorMessage"] = $"Could not send the email now. Please wait {AccountSecurity.ResendWaitSeconds} seconds and try again.";
        }

        return await RedirectToRoleDashboardAsync(user);
    }

    private async Task<bool> SendVerificationAsync(ApplicationUser user)
    {
        var sent = await _security.SendEmailVerificationAsync(user,
            code => Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, code }, Request.Scheme)!);

        if (sent)
            await AuditAsync(user.Id, AccountAudit.EmailVerificationSent, user.Id, new { user.Email });

        return sent;
    }

    private async Task<bool> HasMustChangeClaimAsync(ApplicationUser user) =>
        (await _userManager.GetClaimsAsync(user)).Any(c => c.Type == AccountSecurity.MustChangePasswordClaim);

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
