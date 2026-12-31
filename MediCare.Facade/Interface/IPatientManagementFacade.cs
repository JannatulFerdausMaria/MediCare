using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

/// <summary>
/// Patient Management (Task 23, Must): staff patient search and edit, duplicate detection, merge.
/// Patients are hospital-wide (one patient can visit any branch). Visits on a profile follow the user's branches.
/// </summary>
public interface IPatientManagementFacade
{
    Task<PatientListModel> SearchAsync(PatientFilter? filter);

    Task<Patient?> GetAsync(int patientId);

    Task<Patient?> GetByNoAsync(string patientNo);

    // Profile with record counts, recent visits (only in the given branches) and possible duplicates.
    Task<PatientProfile?> GetProfileAsync(int patientId, BranchScope scope);

    // Active records that may be the same person as these details (register / edit warning).
    Task<List<DuplicateMatch>> FindMatchesAsync(PatientDetailsInput input, int? excludePatientId);

    // Checks the input (gender, blood group, dates). Null = OK.
    string? Validate(PatientDetailsInput input);

    Task<PatientSaveResult> RegisterAsync(PatientDetailsInput input);

    // rowVersion = the version the user opened. Fails when someone else saved the patient in between.
    Task<PatientSaveResult> UpdateAsync(int patientId, PatientDetailsInput input, byte[] rowVersion);

    Task<PatientSaveResult> SetActiveAsync(int patientId, bool active, byte[] rowVersion);

    // Hospital-wide scan of active patients. level: null = all, or DuplicateLevel.Strong / Possible.
    Task<DuplicateListModel> FindDuplicatePairsAsync(string? level);

    Task<MergePreview?> GetMergePreviewAsync(int keepPatientId, int duplicatePatientId);

    Task<MergeResult> MergeAsync(int keepPatientId, int duplicatePatientId, byte[] keepRowVersion, byte[] duplicateRowVersion);
}
