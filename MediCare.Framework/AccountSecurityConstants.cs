namespace MediCare.Framework
{
    /// <summary>
    /// Task 20: Account security (FR-01 email verify, FR-02 password reset).
    /// Forgot password, reset password by email link, change password, verify email,
    /// and "must change password at first login" for staff accounts made by the Super Admin.
    /// </summary>
    public static class AccountSecurity
    {
        // UserClaim row (Identity claim) that says: this user must choose a new password before using the app.
        // Added when the Super Admin creates a staff account or sets a new password for a user.
        // Removed when the user changes / resets the password themself.
        public const string MustChangePasswordClaim = "medicare:must_change_password";
        public const string MustChangePasswordValue = "true";

        // Email links (reset password, verify email) stop working after this many hours.
        public const int LinkValidHours = 2;

        // The same email (reset / verify) is not sent again to one account within this many seconds.
        public const int ResendWaitSeconds = 60;
    }

    /// <summary>
    /// Task 20: AuditLog.Action values for account security. Passwords and links are never written to the log.
    /// </summary>
    public static class AccountAudit
    {
        public const string PasswordResetRequested = "PasswordResetRequested";
        public const string PasswordResetDone = "PasswordResetByEmail";
        public const string PasswordChanged = "PasswordChanged";
        public const string EmailVerificationSent = "EmailVerificationSent";
        public const string EmailVerified = "EmailVerified";
    }
}
