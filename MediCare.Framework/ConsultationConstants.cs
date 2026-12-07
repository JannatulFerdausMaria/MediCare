namespace MediCare.Framework
{
    /// <summary>
    /// Allowed values for Consultation.Status.
    /// Flow: InProgress (doctor is writing) -> Completed (finalized, notes locked).
    /// </summary>
    public static class ConsultationStatus
    {
        public const string InProgress = "InProgress";
        public const string Completed = "Completed";

        public static readonly string[] All = { InProgress, Completed };
    }

    /// <summary>
    /// Allowed values for ClinicalNote.NoteType. One "current" note of each type per consultation.
    /// </summary>
    public static class ClinicalNoteType
    {
        public const string ChiefComplaint = "ChiefComplaint";
        public const string ClinicalNotes = "ClinicalNotes";   // history, examination findings
        public const string Diagnosis = "Diagnosis";
        public const string Plan = "Plan";                     // advice, plan, investigations
        public const string Allergies = "Allergies";           // drug allergies (Task 9: used for prescription warnings)

        // Display order on every screen.
        public static readonly string[] All = { ChiefComplaint, Allergies, ClinicalNotes, Diagnosis, Plan };

        // Must be filled before the consultation can be finalized.
        public static readonly string[] RequiredToFinalize = { ChiefComplaint, Diagnosis };

        public static string Label(string type) => type switch
        {
            ChiefComplaint => "Chief Complaint",
            ClinicalNotes => "Clinical Notes (history / examination)",
            Diagnosis => "Diagnosis",
            Plan => "Advice / Plan",
            Allergies => "Drug Allergies",
            _ => type
        };
    }

    /// <summary>
    /// Allowed values for ClinicalNote.ApprovalStatus.
    ///   Draft      - consultation still InProgress, the doctor can change it.
    ///   Final      - locked. The current version. Can only be changed by an amendment.
    ///   Superseded - an older version that was amended. Kept forever, never changed again.
    /// </summary>
    public static class ClinicalNoteStatus
    {
        public const string Draft = "Draft";
        public const string Final = "Final";
        public const string Superseded = "Superseded";
    }

    /// <summary>
    /// Limits for the consultation screens. Change here to change the whole module.
    /// </summary>
    public static class ConsultationRules
    {
        // Longest text for one clinical note.
        public const int MaxNoteLength = 4000;

        // Amendment reason length.
        public const int MinAmendReasonLength = 5;
        public const int MaxAmendReasonLength = 300;

        // Follow-up date can be at most this far ahead.
        public const int MaxFollowUpDays = 365;

        // Allowed ranges for vitals (anything outside is refused as a typing mistake).
        public const decimal PulseMin = 20, PulseMax = 250;          // beats per minute
        public const decimal TempMin = 90, TempMax = 110;            // degrees Fahrenheit
        public const decimal SpO2Min = 50, SpO2Max = 100;            // percent
        public const decimal WeightMin = 0.5m, WeightMax = 400;      // kg
        public const decimal HeightMin = 30, HeightMax = 250;        // cm
        public const int SystolicMin = 50, SystolicMax = 260;        // mmHg
        public const int DiastolicMin = 30, DiastolicMax = 160;      // mmHg
    }
}
