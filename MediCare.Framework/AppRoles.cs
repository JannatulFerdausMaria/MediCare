namespace MediCare.Framework
{
    /// <summary>
    /// Role names used across the application.
    /// These must match the role names seeded by IdentitySeeder.
    /// </summary>
    public static class AppRoles
    {
        public const string SystemAdministrator = "SystemAdministrator";
        public const string BranchManager = "BranchManager";
        public const string Doctor = "Doctor";
        public const string Receptionist = "Receptionist";
        public const string Nurse = "Nurse";
        public const string Patient = "Patient";

        // Comma-separated list for [Authorize(Roles = AppRoles.Staff)].
        // ASP.NET Core treats a comma-separated list as "any of these roles".
        public const string Staff = BranchManager + "," + Doctor + "," + Receptionist + "," + Nurse;

        // Display-friendly role name for the UI.
        public static string DisplayName(string role) => role switch
        {
            SystemAdministrator => "System Administrator",
            BranchManager => "Branch Manager",
            _ => role
        };
    }
}
