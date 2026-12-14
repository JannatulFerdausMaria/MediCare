using System.Security.Claims;
using System.Text;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Task 20: account security helpers.
///  - Sends the "reset password" and "verify email" emails (through the email sender of Task 12:
///    in Sandbox mode the email is a .eml file in App_Data/notification-outbox).
///  - Adds / removes the "must change password" claim.
/// The links are sent straight away (not through the Notification table), so the secret link is never
/// saved in the database or in the audit log.
/// </summary>
public class AccountSecurityHelper
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AccountSecurityHelper> _logger;

    public AccountSecurityHelper(
        UserManager<ApplicationUser> userManager,
        IEmailSender emailSender,
        IMemoryCache cache,
        ILogger<AccountSecurityHelper> logger)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _cache = cache;
        _logger = logger;
    }

    // ---------------- Emails ----------------

    // Builds a reset link and emails it. Returns false when it was not sent (too soon, or the sender failed).
    public async Task<bool> SendPasswordResetAsync(ApplicationUser user, Func<string, string> buildLink)
    {
        if (string.IsNullOrWhiteSpace(user.Email) || TooSoon("reset", user.Id))
            return false;

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = buildLink(Encode(token));

        var body = new StringBuilder()
            .AppendLine($"Dear {user.FullName},")
            .AppendLine()
            .AppendLine("We got a request to reset your MediCare password.")
            .AppendLine("Open this link to choose a new password:")
            .AppendLine()
            .AppendLine(link)
            .AppendLine()
            .AppendLine($"The link works for {AccountSecurity.LinkValidHours} hours and only once.")
            .AppendLine("If you did not ask for this, ignore this email. Your password stays the same.")
            .AppendLine()
            .AppendLine("MediCare")
            .ToString();

        return await SendAsync(user.Email, "Reset your MediCare password", body);
    }

    // Builds a verify link and emails it. Returns false when it was not sent.
    public async Task<bool> SendEmailVerificationAsync(ApplicationUser user, Func<string, string> buildLink)
    {
        if (string.IsNullOrWhiteSpace(user.Email) || user.EmailConfirmed || TooSoon("verify", user.Id))
            return false;

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var link = buildLink(Encode(token));

        var body = new StringBuilder()
            .AppendLine($"Dear {user.FullName},")
            .AppendLine()
            .AppendLine("Welcome to MediCare. Please verify your email address by opening this link:")
            .AppendLine()
            .AppendLine(link)
            .AppendLine()
            .AppendLine($"The link works for {AccountSecurity.LinkValidHours} hours.")
            .AppendLine("You can ask for a new link from your dashboard.")
            .AppendLine()
            .AppendLine("MediCare")
            .ToString();

        return await SendAsync(user.Email, "Verify your MediCare email", body);
    }

    // The token is put in the link in a URL-safe form; this turns it back.
    public static string? Decode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;

        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string Encode(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    // One email of a kind per account per minute (stops someone filling a mailbox).
    private bool TooSoon(string kind, string userId)
    {
        var key = $"account-email:{kind}:{userId}";

        if (_cache.TryGetValue(key, out _))
            return true;

        _cache.Set(key, true, TimeSpan.FromSeconds(AccountSecurity.ResendWaitSeconds));
        return false;
    }

    private async Task<bool> SendAsync(string email, string subject, string body)
    {
        try
        {
            var result = await _emailSender.SendAsync(email, subject, body, CancellationToken.None);

            if (!result.Success)
                _logger.LogWarning("Account email '{Subject}' to {Email} was refused: {Response}", subject, email, result.Response);

            return result.Success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Account email '{Subject}' to {Email} could not be sent.", subject, email);
            return false;
        }
    }

    // ---------------- Must change password ----------------

    public static bool MustChangePassword(ClaimsPrincipal user) =>
        user.HasClaim(AccountSecurity.MustChangePasswordClaim, AccountSecurity.MustChangePasswordValue);

    public async Task SetMustChangePasswordAsync(ApplicationUser user)
    {
        var claims = await _userManager.GetClaimsAsync(user);

        if (!claims.Any(c => c.Type == AccountSecurity.MustChangePasswordClaim))
        {
            await _userManager.AddClaimAsync(user,
                new Claim(AccountSecurity.MustChangePasswordClaim, AccountSecurity.MustChangePasswordValue));
        }
    }

    public async Task ClearMustChangePasswordAsync(ApplicationUser user)
    {
        var claims = (await _userManager.GetClaimsAsync(user))
            .Where(c => c.Type == AccountSecurity.MustChangePasswordClaim)
            .ToList();

        if (claims.Count > 0)
            await _userManager.RemoveClaimsAsync(user, claims);
    }
}
