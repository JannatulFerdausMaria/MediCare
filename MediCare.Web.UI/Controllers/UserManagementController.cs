using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// User Management (Task 19). Super Admin (System Administrator) only.
/// - Create staff accounts (Admin, Branch Manager, Doctor, Nurse, Receptionist, Accountant).
/// - Give / change the role of any user (also a self-registered patient who joins the staff).
/// - Link a Doctor login to the doctor profile; give branches to staff.
/// - Activate / deactivate (never delete), unlock, reset password (passwords are never shown).
/// Every change is in the Audit Log. The last active Super Admin cannot lose the role.
/// </summary>
[Authorize(Roles = AppRoles.UserAdmin)]
[Route(UrlRewrite.AdminUrl.Users)]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserManagementFacade _facade;
    private readonly IAuditLogFacade _audit;
    private readonly AccountSecurityHelper _security;

    public UserManagementController(
        UserManager<ApplicationUser> userManager,
        IUserManagementFacade facade,
        IAuditLogFacade audit,
        AccountSecurityHelper security)
    {
        _userManager = userManager;
        _facade = facade;
        _audit = audit;
        _security = security;
    }

    // GET /admin/users
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] UserFilter? filter)
    {
        return View(await _facade.SearchAsync(filter));
    }

    // ---------------- Create staff account ----------------

    // GET /admin/users/create
    [HttpGet("create")]
    public async Task<IActionResult> Create(string? role = null)
    {
        var model = new StaffCreateViewModel { Role = role ?? string.Empty };
        await FillCreateListsAsync(model);
        return View(model);
    }

    // POST /admin/users/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StaffCreateViewModel model)
    {
        model.BranchIds = model.BranchIds.Distinct().ToList();

        // Patients register themselves on the public website.
        if (!StaffRoles().Contains(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Select a staff role.");

        if (ModelState.IsValid && await _userManager.FindByEmailAsync(model.Email.Trim()) != null)
            ModelState.AddModelError(nameof(model.Email), "This email address is already registered.");

        // All checks first, so a half-made account is never left behind.
        if (ModelState.IsValid && model.Role == AppRoles.Doctor)
            AddError(await _facade.ValidateDoctorLinkAsync(null, model.DoctorId), nameof(model.DoctorId));

        if (ModelState.IsValid)
        {
            if (!AppRoles.CanHaveBranch(model.Role)) model.BranchIds.Clear();
            AddError(await _facade.ValidateBranchesAsync(model.Role, model.BranchIds), nameof(model.BranchIds));
        }

        if (!ModelState.IsValid)
        {
            await FillCreateListsAsync(model);
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            PhoneNumber = model.PhoneNumber,
            FullName = model.FullName.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _userManager.CreateAsync(user, model.Password);

        if (!created.Succeeded)
        {
            foreach (var error in created.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            await FillCreateListsAsync(model);
            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);

        if (!roleResult.Succeeded)
        {
            // Without a role the account is useless: remove it again.
            await _userManager.DeleteAsync(user);

            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            await FillCreateListsAsync(model);
            return View(model);
        }

        // Task 20: the password typed here is temporary. At first login the user must choose their own.
        await _security.SetMustChangePasswordAsync(user);

        if (model.Role == AppRoles.Doctor)
            await _facade.SetDoctorLinkAsync(user.Id, model.DoctorId);

        if (model.BranchIds.Count > 0)
            await _facade.SetBranchesAsync(user.Id, model.BranchIds, Me());

        await AuditAsync(UserAudit.StaffCreated, user.Id, new
        {
            user.FullName,
            user.Email,
            model.Role,
            model.DoctorId,
            model.BranchIds
        });

        TempData["SuccessMessage"] =
            $"{AppRoles.DisplayName(model.Role)} account created for {user.FullName}. " +
            "Give them the email and temporary password; they log in from the same login page " +
            "and must choose their own password at first login.";

        return RedirectToAction(nameof(Edit), new { id = user.Id });
    }

    // ---------------- Edit ----------------

    // GET /admin/users/{id}/edit
    [HttpGet("{id}/edit")]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        return View(await BuildEditModelAsync(user));
    }

    // POST /admin/users/{id}/details
    [HttpPost("{id}/details")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDetails(string id, UserDetailsInput input)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (!ModelState.IsValid)
            return BackWithError(id, ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);

        var email = input.Email.Trim();
        var old = new { user.FullName, user.Email, user.PhoneNumber };

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var other = await _userManager.FindByEmailAsync(email);
            if (other != null && other.Id != user.Id)
                return BackWithError(id, "This email address is already used by another account.");

            // The email is also the login name.
            user.Email = email;
            user.UserName = email;
        }

        user.FullName = input.FullName.Trim();
        user.PhoneNumber = input.PhoneNumber;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BackWithError(id, string.Join(" ", result.Errors.Select(e => e.Description)));

        await AuditAsync(UserAudit.DetailsChanged, user.Id, new { Old = old, New = new { user.FullName, user.Email, user.PhoneNumber } });

        TempData["SuccessMessage"] = "Details saved.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // POST /admin/users/{id}/access  (role + doctor link + branches)
    [HttpPost("{id}/access")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAccess(string id, UserAccessInput access)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        var role = access.Role ?? string.Empty;
        var branchIds = access.BranchIds.Distinct().ToList();

        if (!AppRoles.AssignableRoles.Contains(role))
            return BackWithError(id, "Select a valid role.");

        var currentRoles = await _userManager.GetRolesAsync(user);
        var roleChanged = currentRoles.Count != 1 || currentRoles[0] != role;

        // You cannot change your own role (so the Super Admin never locks themself out).
        if (roleChanged && user.Id == Me())
            return BackWithError(id, "You cannot change your own role. Ask another Super Admin.");

        // Keep at least one active Super Admin.
        if (roleChanged && currentRoles.Contains(AppRoles.SystemAdministrator) && role != AppRoles.SystemAdministrator
            && user.IsActive && await _facade.CountActiveInRoleAsync(AppRoles.SystemAdministrator) <= 1)
        {
            return BackWithError(id, "This is the last active Super Admin. Make another Super Admin first.");
        }

        var links = await _facade.GetLinksAsync(user.Id);

        // The Patient screens need a patient profile (made at public registration).
        if (role == AppRoles.Patient && !links.HasPatientProfile)
            return BackWithError(id, "This user has no patient profile, so the Patient role cannot be given.");

        if (role == AppRoles.Doctor)
        {
            var check = await _facade.ValidateDoctorLinkAsync(user.Id, access.DoctorId);
            if (!check.Success) return BackWithError(id, check.Error!);
        }

        if (!AppRoles.CanHaveBranch(role)) branchIds.Clear();

        var branchCheck = await _facade.ValidateBranchesAsync(role, branchIds);
        if (!branchCheck.Success) return BackWithError(id, branchCheck.Error!);

        // ---- Apply ----
        if (roleChanged)
        {
            if (currentRoles.Count > 0)
            {
                var removed = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removed.Succeeded)
                    return BackWithError(id, string.Join(" ", removed.Errors.Select(e => e.Description)));
            }

            var added = await _userManager.AddToRoleAsync(user, role);
            if (!added.Succeeded)
            {
                // Put the old roles back so the user is never left without a role.
                await _userManager.AddToRolesAsync(user, currentRoles);
                return BackWithError(id, string.Join(" ", added.Errors.Select(e => e.Description)));
            }
        }

        await _facade.SetDoctorLinkAsync(user.Id, role == AppRoles.Doctor ? access.DoctorId : null);
        await _facade.SetBranchesAsync(user.Id, branchIds, Me());

        // Signs the user out of other browsers within a minute, so the new role / menu is used.
        if (roleChanged)
            await _userManager.UpdateSecurityStampAsync(user);

        await AuditAsync(UserAudit.AccessChanged, user.Id, new
        {
            OldRoles = currentRoles,
            NewRole = role,
            OldDoctorId = links.DoctorId,
            NewDoctorId = role == AppRoles.Doctor ? access.DoctorId : null,
            OldBranchIds = links.BranchIds,
            NewBranchIds = branchIds
        });

        TempData["SuccessMessage"] = roleChanged
            ? $"Role changed to {AppRoles.DisplayName(role)}. The user must log in again to see the new menu."
            : "Access saved.";

        return RedirectToAction(nameof(Edit), new { id });
    }

    // POST /admin/users/{id}/password
    [HttpPost("{id}/password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id, UserPasswordInput input)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (!ModelState.IsValid)
            return BackWithError(id, ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, input.NewPassword);

        if (!result.Succeeded)
            return BackWithError(id, string.Join(" ", result.Errors.Select(e => e.Description)));

        // A new password also unlocks the account.
        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);

        // Task 20: the admin knows this password, so the user must change it at next login
        // (not when the Super Admin sets their own password here).
        var isSelf = user.Id == Me();
        if (!isSelf)
            await _security.SetMustChangePasswordAsync(user);

        // The password itself is never written to the log.
        await AuditAsync(UserAudit.PasswordReset, user.Id, new { user.Email });

        TempData["SuccessMessage"] = isSelf
            ? "Password changed."
            : "Password changed. Give the new password to the user privately. They must choose their own password at next login.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // POST /admin/users/{id}/status
    [HttpPost("{id}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(string id, bool active)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (!active)
        {
            if (user.Id == Me())
                return BackWithError(id, "You cannot deactivate your own account.");

            if (await _userManager.IsInRoleAsync(user, AppRoles.SystemAdministrator) && user.IsActive
                && await _facade.CountActiveInRoleAsync(AppRoles.SystemAdministrator) <= 1)
            {
                return BackWithError(id, "This is the last active Super Admin and cannot be deactivated.");
            }
        }

        user.IsActive = active;
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        // Deactivated: signed out everywhere within a minute (login is already blocked for inactive users).
        await _userManager.UpdateSecurityStampAsync(user);

        await AuditAsync(active ? UserAudit.Activated : UserAudit.Deactivated, user.Id, new { user.Email });

        TempData["SuccessMessage"] = active ? "Account activated." : "Account deactivated. The user can no longer log in.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // POST /admin/users/{id}/unlock
    [HttpPost("{id}/unlock")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unlock(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);

        await AuditAsync(UserAudit.Unlocked, user.Id, new { user.Email });

        TempData["SuccessMessage"] = "Account unlocked.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // ---------------- Helpers ----------------

    private string Me() => _userManager.GetUserId(User)!;

    private static IEnumerable<string> StaffRoles() => AppRoles.AssignableRoles.Where(r => r != AppRoles.Patient);

    private void AddError(SimpleResult result, string key)
    {
        if (!result.Success) ModelState.AddModelError(key, result.Error ?? "Invalid value.");
    }

    private IActionResult BackWithError(string id, string error)
    {
        TempData["ErrorMessage"] = error;
        return RedirectToAction(nameof(Edit), new { id });
    }

    private async Task FillCreateListsAsync(StaffCreateViewModel model)
    {
        var lookups = await _facade.GetLookupsAsync(null);

        model.RoleOptions = StaffRoles()
            .Select(r => new SelectListItem(AppRoles.DisplayName(r), r, r == model.Role))
            .ToList();

        model.DoctorOptions = DoctorOptions(lookups, model.DoctorId);
        model.BranchOptions = BranchOptions(lookups, model.BranchIds);
    }

    private async Task<UserEditViewModel> BuildEditModelAsync(ApplicationUser user)
    {
        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var links = await _facade.GetLinksAsync(user.Id);
        var lookups = await _facade.GetLookupsAsync(user.Id);
        var currentRole = AppRoles.PrimaryRole(roles) ?? string.Empty;

        return new UserEditViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive,
            IsLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow,
            CreatedAt = user.CreatedAt,
            IsSelf = user.Id == Me(),
            CurrentRoles = roles,
            Links = links,
            Access = new UserAccessInput
            {
                Role = currentRole,
                DoctorId = links.DoctorId,
                BranchIds = links.BranchIds
            },
            RoleOptions = AppRoles.AssignableRoles
                .Select(r => new SelectListItem(AppRoles.DisplayName(r), r, r == currentRole,
                    disabled: r == AppRoles.Patient && !links.HasPatientProfile))
                .ToList(),
            DoctorOptions = DoctorOptions(lookups, links.DoctorId),
            BranchOptions = BranchOptions(lookups, links.BranchIds)
        };
    }

    private static List<SelectListItem> DoctorOptions(UserLookups lookups, int? selected)
        => lookups.Doctors
            .Select(d => new SelectListItem($"{d.FullName} ({d.DoctorCode})", d.DoctorId.ToString(), d.DoctorId == selected))
            .ToList();

    private static List<SelectListItem> BranchOptions(UserLookups lookups, ICollection<int> selected)
        => lookups.Branches
            .Select(b => new SelectListItem(b.BranchName, b.BranchId.ToString(), selected.Contains(b.BranchId)))
            .ToList();

    // A failure here never blocks the change itself.
    private async Task AuditAsync(string action, string userId, object values)
    {
        try
        {
            await _audit.LogAsync(Me(), action, UserAudit.EntityName, userId, values,
                HttpAuditUserProvider.IpOf(HttpContext), HttpAuditUserProvider.UserAgentOf(HttpContext));
        }
        catch (Exception)
        {
            // The audit row is lost, the change is kept.
        }
    }
}
