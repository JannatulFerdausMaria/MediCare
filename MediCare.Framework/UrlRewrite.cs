namespace MediCare.Framework
{
    public static class UrlRewrite
    {
        public static class AdminUrl
        {
            public const string Dashboard = "admin/dashboard";
            public const string DoctorSchedules = "admin/doctor-schedules";
            public const string ScheduleExceptions = "admin/schedule-exceptions";
            public const string Appointments = "admin/appointments";
            public const string Waitlist = "admin/waitlist";   // Task 26

            // Branch working hours and holidays (Task 25)
            public const string BranchHours = "admin/branch-hours";
            public const string BranchHolidays = "admin/branch-holidays";

            public const string Specialties = "admin/specialties";

            // Billing (Task 10)
            public const string ServicePrices = "admin/service-prices";

            // SMS & Email Notification (Task 12)
            public const string Notifications = "admin/notifications";

            // Reports & Analytics (Task 13)
            public const string Reports = "admin/reports";

            // Audit & Compliance (Task 14)
            public const string AuditLog = "admin/audit-log";

            // System Configuration (Task 15)
            public const string Settings = "admin/settings";

            // MediCare AI Assistant (Task 16)
            public const string AiAssistant = "admin/ai-assistant";
            public const string AiLog = "admin/ai-log";

            // User Management (Task 19): staff accounts, roles, doctor link, branches
            public const string Users = "admin/users";
        }

        public static class StaffUrl
        {
            public const string Dashboard = "staff/dashboard";

            // One dashboard per role (Task 19). Full URL = Dashboard + "/" + the part below.
            public const string DoctorDashboard = "doctor";
            public const string NurseDashboard = "nurse";
            public const string ReceptionDashboard = "reception";
            public const string AccountsDashboard = "accounts";
            public const string BranchDashboard = "branch";

            // Queue & Token (Task 7)
            public const string CheckIn = "staff/check-in";
            public const string Queue = "staff/queue";
            public const string QueueDisplay = "staff/queue-display";

            // Consultation (Task 8)
            public const string Consultations = "staff/consultations";
            public const string PatientHistory = "staff/patient-history";

            // Prescription (Task 9)
            public const string Prescriptions = "staff/prescriptions";

            // Billing & Invoice (Task 10)
            public const string Invoices = "staff/invoices";

            // Payment & Refund (Task 11)
            public const string Payments = "staff/payments";

            // Doctor AI Assistant (Task 16): note draft + approval, patient history summary
            public const string AiAssistant = "staff/ai-assistant";

            // Referral (Task 17)
            public const string Referrals = "staff/referrals";

            // Insurance & Claims (Task 18)
            public const string Insurance = "staff/insurance";

            // Patient Management (Task 23): search, register, edit, duplicates, merge
            public const string Patients = "staff/patients";
        }

        /// <summary>
        /// Public website (no login needed).
        /// </summary>
        public static class PublicUrl
        {
            public const string Doctors = "doctors";
            public const string Departments = "departments";
            public const string ChatBox = "chat";   // Task 28
        }

        public static class PatientUrl
        {
            public const string Appointments = "patient/appointments";
            public const string Waitlist = "patient/waitlist";   // Task 26
            public const string Prescriptions = "patient/prescriptions";
            public const string Invoices = "patient/invoices";

            // Feedback after a completed visit (Task 13)
            public const string Feedback = "patient/feedback";

            // Patient Health Assistant (Task 16)
            public const string Assistant = "patient/assistant";

            // My referrals (Task 17)
            public const string Referrals = "patient/referrals";

            // My insurance policies and claims (Task 18)
            public const string Insurance = "patient/insurance";
        }

        /// <summary>
        /// Payment gateway (Task 11). The sandbox checkout page stands in for the gateway's own website.
        /// The webhook is called by the gateway (server to server), no login, checked by its signature.
        /// </summary>
        public static class GatewayUrl
        {
            public const string SandboxCheckout = "sandbox-pay";
            public const string SandboxWebhook = "api/payments/webhook/sandbox";
        }
    }
}
