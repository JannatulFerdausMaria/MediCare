using MediCare.DataAccess.Models;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

/// <summary>
/// Patient Management (Task 23): staff search, edit, duplicate check and merge.
/// Patients are hospital-wide (one patient can visit any branch), so these lists are not branch filtered.
/// Appointment rows on a profile are filtered by the caller's branches.
/// </summary>
public interface IPatientManagementRepository
{
    // Name, phone, Patient No or email contains the text. active: true / false / null = both. Newest first.
    Task<List<Patient>> SearchAsync(string? text, bool? active, int take);

    Task<Patient?> GetAsync(int patientId);

    // By Patient No (exact). Tracked.
    Task<Patient?> GetByNoAsync(string patientNo);

    // Active patients that could be the same person as the given details:
    // phone ends with the same last digits, same email, or same name (any date of birth).
    Task<List<PatientMatchRow>> FindCandidatesAsync(string phoneTail, string? email, string fullName, int? excludePatientId);

    // Every active patient (few columns) for the hospital-wide duplicate scan.
    Task<List<PatientMatchRow>> GetActiveMatchRowsAsync();

    Task<PatientLinkCounts> CountLinksAsync(int patientId);

    // Newest appointments first. branchIds null = all branches.
    Task<List<PatientVisitRow>> GetRecentVisitsAsync(int patientId, IReadOnlyCollection<int>? branchIds, int take);

    // Saves a changed patient. rowVersion = the version the user saw. False = someone else changed it first.
    Task<bool> SaveAsync(Patient patient, byte[] rowVersion);

    Task AddAsync(Patient patient);

    // Moves every record of the duplicate to the kept patient, copies the given fields (already set on keep),
    // moves the login when asked, and deactivates the duplicate. All in one transaction.
    // Returns null when one of the two rows was changed by someone else after the user opened the page.
    Task<PatientLinkCounts?> MergeAsync(Patient keep, byte[] keepRowVersion, Patient duplicate, byte[] duplicateRowVersion,
                                        bool moveLogin);

    // The patient this (inactive) record was merged into, from the audit log. Null = not merged.
    Task<int?> GetMergedIntoAsync(int patientId);
}
