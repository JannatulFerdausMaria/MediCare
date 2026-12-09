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
        public const string BillingDesk = SystemAdministrator + "," + BranchManager + "," + Receptionist;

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

        // Everyone who works in the hospital (can open the waiting-room display).
        public const string AllStaff = SystemAdministrator + "," + Staff;

        // Display-friendly role name for the UI.
        public static string DisplayName(string role) => role switch
        {
            SystemAdministrator => "System Administrator",
            BranchManager => "Branch Manager",
            _ => role
        };
    }
}
