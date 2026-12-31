namespace MediCare.Framework
{
    /// <summary>
    /// Patient Management (Task 23): fixed lists and rules.
    /// </summary>
    public static class PatientRules
    {
        public static readonly string[] Genders = { "Male", "Female", "Other" };

        public static readonly string[] BloodGroups = { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" };

        // Rows on the search list (use search to find others).
        public const int MaxListRows = 100;

        // Pairs on the duplicate list.
        public const int MaxDuplicatePairs = 200;

        // How many recent appointments are shown on a patient's profile.
        public const int RecentAppointments = 10;
    }

    /// <summary>
    /// How sure the system is that two patient records are the same person.
    /// </summary>
    public static class DuplicateLevel
    {
        public const string Strong = "Strong";      // same email, or same name + date of birth, or same phone + same name
        public const string Possible = "Possible";  // same phone, different name (often a family member)
    }

    /// <summary>
    /// Patient Management (Task 23): audit actions written by the controller.
    /// Changes to the Patient row are also logged automatically by AuditSaveChangesInterceptor (Task 14).
    /// </summary>
    public static class PatientAudit
    {
        public const string EntityName = "Patient";

        public const string Registered = "PatientRegisteredByStaff";
        public const string DetailsChanged = "PatientDetailsChanged";
        public const string Activated = "PatientActivated";
        public const string Deactivated = "PatientDeactivated";

        // Written on the record that is kept.
        public const string Merged = "PatientMerged";

        // Written on the duplicate record (EntityId = the duplicate). Used to show "merged into ...".
        public const string MergedInto = "PatientMergedInto";
    }
}
