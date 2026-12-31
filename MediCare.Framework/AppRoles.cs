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

        // Task 19: Accountant (billing, payments, refunds request, insurance claims). Role Id 7.
        public const string Accountant = "Accountant";

        // Comma-separated list for [Authorize(Roles = AppRoles.Staff)].
        // ASP.NET Core treats a comma-separated list as "any of these roles".
        public const string Staff = BranchManager + "," + Doctor + "," + Receptionist + "," + Nurse + "," + Accountant;

        // Roles that can book, cancel and reschedule appointments for a patient.
        public const string AppointmentDesk = SystemAdministrator + "," + BranchManager + "," + Receptionist;

        // Roles that check patients in, give queue tokens and register walk-in patients.
        public const string QueueDesk = AppointmentDesk;

        // Roles that run a doctor's queue (call / skip / recall / done).
        public const string QueueCaller = SystemAdministrator + "," + BranchManager + "," + Doctor + "," + Nurse;

        // Roles that open consultations, record vitals and read patient history (Task 8).
        public const string ClinicalTeam = SystemAdministrator + "," + Doctor + "," + Nurse;

        // Roles that write / finalize / amend clinical notes (chief complaint, notes, diagnosis, plan).
        // Nurses record vitals only.
        public const string ClinicalWriter = SystemAdministrator + "," + Doctor;

        // Billing desk (Task 10): make invoices, add items, give discount within own limit, finalize, print.
        public const string BillingDesk = SystemAdministrator + "," + BranchManager + "," + Receptionist + "," + Accountant;

        // Approve / reject a discount above the desk limit, cancel a finalized invoice, edit the price list.
        public const string BillingApprover = SystemAdministrator + "," + BranchManager;

        // SMS & Email notifications (Task 12): delivery log is visible to these roles.
        public const string NotificationViewer = SystemAdministrator + "," + BranchManager;

        // Templates, test message, retry / cancel: System Administrator only.
        public const string NotificationAdmin = SystemAdministrator;

        // Reports & Analytics (Task 13): dashboards and CSV / PDF export.
        // Branch Manager sees only the branches given to them (UserBranch). Admin sees all branches.
        public const string ReportViewer = SystemAdministrator + "," + BranchManager;

        // Give / take away a Branch Manager's branches (report scope): System Administrator only.
        public const string ReportAdmin = SystemAdministrator;

        // Audit log viewer (Task 14, FR-58). Branch Manager sees only their branch (UserBranch).
        public const string AuditViewer = SystemAdministrator + "," + BranchManager;

        // System Settings (Task 15, FR-59). Settings are hospital-wide: Branch Manager can only read them.
        public const string SettingsViewer = SystemAdministrator + "," + BranchManager;

        // Change / reset a setting: System Administrator only.
        public const string SettingsAdmin = SystemAdministrator;

        // MediCare AI Assistant (Task 16).
        // Doctor AI: note drafts need approval by the doctor (ClinicalWriter), history summary for the clinical team.
        public const string AiDoctor = ClinicalWriter;

        // Data questions on reports (Branch Manager only sees their own branches, same as Reports).
        public const string AiDataAssistant = ReportViewer;

        // AI usage log (every AI request): System Administrator only (it can hold patient questions).
        public const string AiLogViewer = SystemAdministrator;

        // Referral (Task 17, FR-35).
        // Write: a doctor (or Admin) refers a patient from a consultation, accepts / completes a referral.
        public const string ReferralWriter = ClinicalWriter;

        // See the referral list. Branch Manager: only referrals of their branches, read-only, no clinical records.
        public const string ReferralViewer = SystemAdministrator + "," + BranchManager + "," + Doctor;

        // Insurance & Claims (Task 18, FR-51).
        // Desk: add / edit a patient's policies, make a claim from an invoice, record the insurer's answer,
        // record the claim money received. Branch Manager works only on claims of their branches (UserBranch).
        public const string InsuranceDesk = BillingDesk;

        // Everyone who works in the hospital (can open the waiting-room display).
        public const string AllStaff = SystemAdministrator + "," + Staff;

        // Task 23: Patient Management.
        // Search and open a patient's profile: everyone who works in the hospital.
        public const string PatientViewer = AllStaff;

        // Register a patient, edit contact / personal details: the front desk.
        public const string PatientEditor = AppointmentDesk;

        // Find duplicate patients, merge two records into one, activate / deactivate a record.
        public const string PatientMerger = SystemAdministrator + "," + BranchManager;

        // Task 19: User Management (create staff accounts, give / change roles, link doctor, branches,
        // activate / deactivate, reset password). Super Admin (System Administrator) only.
        public const string UserAdmin = SystemAdministrator;

        // Task 19: one dashboard per role. Each role's dashboard page is locked to that role only.
        public const string DashboardDoctor = Doctor;
        public const string DashboardNurse = Nurse;
        public const string DashboardReception = Receptionist;
        public const string DashboardAccounts = Accountant;
        public const string DashboardBranch = BranchManager;

        // Roles the Super Admin can give from the User Management screen (order = dropdown order).
        public static readonly string[] AssignableRoles =
        {
            SystemAdministrator, BranchManager, Doctor, Nurse, Receptionist, Accountant, Patient
        };

        // Every role the seeder creates, with its fixed Id (Role.Id is text).
        // In SSMS, UserRole.RoleId can be changed by hand: 1 = Admin ... 7 = Accountant.
        public static readonly IReadOnlyDictionary<string, string> RoleIds = new Dictionary<string, string>
        {
            [SystemAdministrator] = "1",
            [BranchManager] = "2",
            [Doctor] = "3",
            [Receptionist] = "4",
            [Nurse] = "5",
            [Patient] = "6",
            [Accountant] = "7"
        };

        // Roles that must have a branch (UserBranch): their screens show only their branch's data.
        public static bool NeedsBranch(string role) => role == BranchManager || role == Receptionist;

        // Roles that can have a branch (optional for the rest of the staff).
        public static bool CanHaveBranch(string role) => role != Patient && role != SystemAdministrator;

        // When a user has more than one role, this order decides the dashboard (first match wins).
        public static readonly string[] DashboardPriority =
        {
            SystemAdministrator, BranchManager, Doctor, Nurse, Receptionist, Accountant, Patient
        };

        // The user's main role (null = no known role).
        public static string? PrimaryRole(IEnumerable<string> roles)
        {
            var set = roles.ToHashSet(StringComparer.OrdinalIgnoreCase);
            return DashboardPriority.FirstOrDefault(set.Contains);
        }

        // Display-friendly role name for the UI.
        public static string DisplayName(string role) => role switch
        {
            SystemAdministrator => "Super Admin",
            BranchManager => "Branch Manager",
            _ => role
        };

        // Bootstrap badge colour for a role.
        public static string Badge(string role) => role switch
        {
            SystemAdministrator => "bg-danger",
            BranchManager => "bg-warning text-dark",
            Doctor => "bg-primary",
            Nurse => "bg-info text-dark",
            Receptionist => "bg-success",
            Accountant => "bg-dark",
            Patient => "bg-secondary",
            _ => "bg-light text-dark"
        };
    }
}
