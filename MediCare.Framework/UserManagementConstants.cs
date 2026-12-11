namespace MediCare.Framework
{
    /// <summary>
    /// User Management (Task 19): audit actions written by the controller.
    /// Changes to ApplicationUser, UserRole and Doctor rows are also logged automatically
    /// by the AuditSaveChangesInterceptor (Task 14). Passwords are never written to the log.
    /// </summary>
    public static class UserAudit
    {
        public const string EntityName = "ApplicationUser";

        public const string StaffCreated = "StaffAccountCreated";
        public const string AccessChanged = "UserAccessChanged";       // role / doctor link / branches
        public const string DetailsChanged = "UserDetailsChanged";
        public const string PasswordReset = "UserPasswordResetByAdmin";
        public const string Unlocked = "UserUnlocked";
        public const string Activated = "UserActivated";
        public const string Deactivated = "UserDeactivated";
    }
}
