using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

public interface IReferralFacade
{
    Task<Referral?> GetByIdAsync(long referralId);
    Task<IEnumerable<Referral>> GetAllAsync();
    Task AddAsync(Referral entity);
    Task UpdateAsync(Referral entity);
    Task DeleteAsync(long referralId);

    // ---- Referral module (Task 17, FR-35) ----

    // Who is looking (linked doctor + departments, Branch Manager branches).
    Task<ReferralViewer> GetViewerAsync(string userId, bool isAdmin, bool isBranchManager);

    // Doctors / departments a patient can be referred to (active assignments only).
    Task<List<ReferralTargetOption>> GetTargetsAsync();

    // Consultation the referral is made from. Null = not found.
    Task<Consultation?> GetConsultationAsync(long consultationId);

    // Doctor (or Admin) refers the patient of a consultation. Record access ends after the
    // "Referral.AccessDays" system setting. The patient gets an SMS / email (if turned on).
    Task<ReferralResult> CreateAsync(ReferralCreateInput input, ReferralViewer viewer);

    // Lists. received/sent = doctor's own lists; all = Admin (all) / Branch Manager (own branches).
    Task<List<ReferralView>> GetReceivedAsync(ReferralViewer viewer, string? status);
    Task<List<ReferralView>> GetSentAsync(ReferralViewer viewer, string? status);
    Task<List<ReferralView>> SearchAsync(ReferralViewer viewer, string? status, string? text);

    // Referrals made in one consultation (consultation screen card).
    Task<List<ReferralView>> GetForConsultationAsync(long consultationId, ReferralViewer viewer);

    // Pending referrals waiting for this doctor.
    Task<int> CountPendingAsync(ReferralViewer viewer);

    // One referral, null when not found or the viewer may not see it.
    Task<ReferralView?> GetViewAsync(long referralId, ReferralViewer viewer);

    // Status history of a referral (from the audit log).
    Task<List<ReferralHistoryItem>> GetHistoryAsync(long referralId);

    // The patient's records, only while the referral gives access. Every open is written to the audit log.
    Task<ReferralRecords?> GetRecordsAsync(long referralId, ReferralViewer viewer, string? ipAddress, string? userAgent);

    // Status changes.
    Task<ReferralResult> AcceptAsync(long referralId, ReferralViewer viewer);
    Task<ReferralResult> DeclineAsync(long referralId, string reason, ReferralViewer viewer, string? ipAddress, string? userAgent);
    Task<ReferralResult> CompleteAsync(long referralId, ReferralViewer viewer);
    Task<ReferralResult> CancelAsync(long referralId, string? reason, ReferralViewer viewer, string? ipAddress, string? userAgent);

    // Patient portal: own referrals, newest first.
    Task<List<ReferralView>> GetForPatientAsync(int patientId);

    // Background job: open referrals past AccessExpiresAt become Expired. Returns how many.
    Task<int> ExpireOverdueAsync();

    // Patient history rule for a login that is a linked doctor: own patient (had a consultation)
    // or an open, not expired referral. Not a linked doctor = true (same rule as the consultation list).
    Task<bool> DoctorCanSeePatientAsync(string userId, int patientId);
}
