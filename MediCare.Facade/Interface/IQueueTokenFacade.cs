namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IQueueTokenFacade
{
    Task<QueueToken?> GetByIdAsync(long queueTokenId);
    Task<IEnumerable<QueueToken>> GetAllAsync();
    Task AddAsync(QueueToken entity);
    Task UpdateAsync(QueueToken entity);
    Task DeleteAsync(long queueTokenId);

    // ---------------- Reception ----------------

    /// <summary>Appointments of one day (Pending / Confirmed / Completed) with their tokens.</summary>
    Task<List<CheckInRow>> GetCheckInListAsync(DateTime date, int? doctorBranchDepartmentId);

    /// <summary>Walk-in tokens (no appointment) of one day.</summary>
    Task<List<QueueToken>> GetWalkInsAsync(DateTime date, int? doctorBranchDepartmentId);

    /// <summary>
    /// Patient arrived for a Confirmed appointment of today: gives the next token number
    /// of that doctor (branch + department) for today.
    /// </summary>
    Task<QueueResult> CheckInAsync(long appointmentId, string priority, string? userId);

    /// <summary>Patient came without an appointment: gives a token for today directly.</summary>
    Task<QueueResult> IssueWalkInTokenAsync(int patientId, int doctorBranchDepartmentId, string priority, string? userId);

    /// <summary>One token with patient and doctor details (token slip).</summary>
    Task<QueueToken?> GetDetailsAsync(long queueTokenId);

    /// <summary>How many patients are before this token in the calling order (0 = next).</summary>
    Task<int> GetPositionAsync(QueueToken token);

    /// <summary>Waiting / Skipped -> Cancelled (wrong token, patient left).</summary>
    Task<QueueResult> CancelAsync(long queueTokenId, string? userId);

    // ---------------- Doctor / Nurse ----------------

    /// <summary>One doctor's queue for one day, sorted for the screen.</summary>
    Task<QueueBoard> GetBoardAsync(int doctorBranchDepartmentId, DateTime date);

    /// <summary>Calls the first waiting patient (Urgent first, then lowest number).</summary>
    Task<QueueResult> CallNextAsync(int doctorBranchDepartmentId, string? userId);

    /// <summary>Calls one waiting patient out of order.</summary>
    Task<QueueResult> CallAsync(long queueTokenId, string? userId);

    /// <summary>Called -> Skipped (patient did not come in).</summary>
    Task<QueueResult> SkipAsync(long queueTokenId, string? userId);

    /// <summary>Skipped -> Called again (the patient came back).</summary>
    Task<QueueResult> RecallAsync(long queueTokenId, string? userId);

    /// <summary>Called -> Completed. The appointment (if any) becomes Completed too.</summary>
    Task<QueueResult> CompleteAsync(long queueTokenId, string? userId);

    // ---------------- Waiting-room display ----------------

    /// <summary>Now serving / next numbers for every doctor that has tokens today.</summary>
    Task<List<QueueDisplayItem>> GetDisplayAsync(int? branchId);
}
