namespace MediCare.Framework
{
    /// <summary>
    /// Audit &amp; Compliance (Task 14, FR-58).
    /// AuditLog.Action values written by the audit module, plus the rules of the audit log viewer.
    /// Other modules keep their own action names (BillingAudit, PaymentAudit, ReportAudit, "PrescriptionFinalized" ...).
    /// </summary>
    public static class AuditAction
    {
        // Account (written by AccountController)
        public const string Login = "Login";
        public const string LoginFailed = "LoginFailed";
        public const string LoginLockedOut = "LoginLockedOut";
        public const string LoginBlocked = "LoginBlocked";     // inactive account tried to log in
        public const string Logout = "Logout";
        public const string Registered = "PatientRegistered";

        // Viewer
        public const string AuditExported = "AuditLogExported";

        // Automatic entries (written by AuditSaveChangesInterceptor): EntityName + suffix, e.g. "DoctorCreated".
        public const string Created = "Created";
        public const string Updated = "Updated";
        public const string Deleted = "Deleted";
        public const string Deactivated = "Deactivated";
        public const string Activated = "Activated";
        public const string StatusChanged = "StatusChanged";

        // User role assigned / removed (UserRole row added / deleted).
        public const string RoleAssigned = "RoleAssigned";
        public const string RoleRemoved = "RoleRemoved";

        // Bootstrap badge for an action (list screen).
        public static string Badge(string action)
        {
            if (action.StartsWith(LoginFailed) || action == LoginLockedOut || action == LoginBlocked) return "bg-danger";
            if (action == Login || action == Logout) return "bg-secondary";
            if (action.EndsWith(Deleted) || action.EndsWith(Deactivated) || action.EndsWith("Cancelled")
                || action.EndsWith("Rejected") || action == RoleRemoved) return "bg-danger-subtle text-danger-emphasis";
            if (action.EndsWith(Created) || action.EndsWith(Activated) || action == RoleAssigned
                || action.EndsWith("Finalized") || action.EndsWith("Approved")) return "bg-success-subtle text-success-emphasis";
            if (action.EndsWith(StatusChanged)) return "bg-warning-subtle text-warning-emphasis";
            if (action.Contains("Export")) return "bg-info-subtle text-info-emphasis";
            return "bg-primary-subtle text-primary-emphasis";
        }
    }

    public static class AuditRules
    {
        public const int PageSize = 50;
        public const int DefaultDays = 7;
        public const int MaxDays = 366;
        public const int MaxExportRows = 10000;

        // Shown when AuditLog.UserId is empty (background job, anonymous visitor).
        public const string SystemUser = "System";

        // Key added at the end of NewValues so a Branch Manager can find rows of their branch.
        // Example: {"Status":"Confirmed","_branch":3}
        public const string BranchKey = "_branch";
    }

    /// <summary>
    /// Groups AuditLog.EntityName values into modules for the "Module" filter.
    /// </summary>
    public static class AuditModule
    {
        public const string Account = "Account & Users";
        public const string Setup = "Branches & Departments";
        public const string Doctors = "Doctors & Schedules";
        public const string Patients = "Patients";
        public const string Appointments = "Appointments & Queue";
        public const string Clinical = "Consultation & Prescription";
        public const string Billing = "Billing & Payments";
        public const string Notifications = "Notifications";
        public const string Reports = "Reports & Feedback";
        public const string Settings = "Settings";
        public const string Ai = "AI Assistant";

        public static readonly IReadOnlyDictionary<string, string[]> Entities = new Dictionary<string, string[]>
        {
            [Account] = new[] { "Account", "ApplicationUser", "UserRole", "Role", "RolePermission", "Permission", "UserBranch", "AuditLog" },
            [Setup] = new[] { "Branch", "Department", "BranchDepartment", "BranchHoliday", "BranchWorkingHour", "BranchService", "DepartmentSpecialty", "ServicePrice" },
            [Doctors] = new[] { "Doctor", "Specialty", "DoctorSpecialty", "DoctorBranchDepartment", "DoctorSchedule", "ScheduleException" },
            [Patients] = new[] { "Patient", "InsurancePolicy" },
            [Appointments] = new[] { "Appointment", "AppointmentWaitlist", "QueueToken" },
            [Clinical] = new[] { "Consultation", "VitalSign", "ClinicalNote", "Prescription", "Referral" },
            [Billing] = new[] { "Invoice", "Payment", "Refund", "InsuranceClaim" },
            [Notifications] = new[] { "Notification", "NotificationTemplate" },
            [Reports] = new[] { "Report", "Feedback" },
            [Settings] = new[] { "SystemSetting" },
            [Ai] = new[] { "AIInteractionLog" }
        };

        public static IEnumerable<string> All => Entities.Keys;

        public static string Of(string entityName)
        {
            foreach (var pair in Entities)
            {
                if (pair.Value.Contains(entityName)) return pair.Key;
            }
            return "Other";
        }
    }
}
