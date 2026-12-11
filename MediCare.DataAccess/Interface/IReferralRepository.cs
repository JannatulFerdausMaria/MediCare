using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IReferralRepository
{
    Task<Referral?> GetByIdAsync(long referralId);
    Task<IEnumerable<Referral>> GetAllAsync();
    Task AddAsync(Referral entity);
    Task UpdateAsync(Referral entity);
    Task DeleteAsync(long referralId);

    // ---- Referral module (Task 17, FR-35) ----

    // One referral with patient, both doctors, both assignments (branch + department) and the consultation.
    Task<Referral?> GetDetailsAsync(long referralId);

    // Same as GetDetailsAsync but tracked, for a status change.
    Task<Referral?> GetForUpdateAsync(long referralId);

    // Referrals sent to this doctor: to the doctor by name, or to one of the doctor's departments
    // with no doctor chosen yet (ToDoctorId null). Newest first.
    Task<List<Referral>> GetReceivedAsync(int doctorId, IReadOnlyCollection<int> branchDepartmentIds, string? status, int take);

    // Referrals made by this doctor. Newest first.
    Task<List<Referral>> GetSentAsync(int doctorId, string? status, int take);

    // Admin / Branch Manager list. branchIds null = all branches; otherwise referrals from OR to these branches.
    Task<List<Referral>> SearchAsync(IReadOnlyCollection<int>? branchIds, string? status, string? text, int take);

    Task<List<Referral>> GetForPatientAsync(int patientId);
    Task<List<Referral>> GetForConsultationAsync(long consultationId);

    // Open (Pending / Accepted) referrals of the same consultation to the same branch-department (and doctor).
    Task<bool> HasOpenDuplicateAsync(long consultationId, int toBranchDepartmentId, int? toDoctorId);

    // Open referrals whose record access has ended (for the expiry job). Tracked.
    Task<List<Referral>> GetOverdueAsync(DateTime now, int take);

    // Number of Pending referrals waiting for this doctor (menu badge / dashboard).
    Task<int> CountPendingReceivedAsync(int doctorId, IReadOnlyCollection<int> branchDepartmentIds);

    // ---- lookups ----

    // Doctor record linked to a login, with the doctor's active assignments.
    Task<Doctor?> GetDoctorByUserIdAsync(string userId);

    // Active assignments (doctor + branch + department) a patient can be referred to.
    Task<List<DoctorBranchDepartment>> GetActiveAssignmentsAsync();

    // One assignment with doctor, branch and department.
    Task<DoctorBranchDepartment?> GetAssignmentAsync(int doctorBranchDepartmentId);

    // Consultation with patient, doctor and appointment slot (for the referring doctor's assignment).
    Task<Consultation?> GetConsultationAsync(long consultationId);

    // Branches given to a Branch Manager (UserBranch).
    Task<List<int>> GetActiveBranchIdsAsync(string userId);

    // True when the doctor has seen this patient in a consultation.
    Task<bool> HasConsultationWithPatientAsync(int doctorId, int patientId);

    // True when the doctor has record access to the patient through an open, not expired referral.
    Task<bool> HasOpenReferralAccessAsync(int doctorId, IReadOnlyCollection<int> branchDepartmentIds, int patientId, DateTime now);

    // Audit rows of one referral (status changes, records viewed), newest first.
    Task<List<AuditLog>> GetAuditsAsync(long referralId, int take);

    // userId -> full name (for the history list).
    Task<Dictionary<string, string>> GetUserNamesAsync(IReadOnlyCollection<string> userIds);

    void Add(Referral entity);
    Task SaveAsync();
}
