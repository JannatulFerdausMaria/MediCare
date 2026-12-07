using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IQueueTokenRepository
{
    Task<QueueToken?> GetByIdAsync(long queueTokenId);
    Task<IEnumerable<QueueToken>> GetAllAsync();
    Task AddAsync(QueueToken entity);
    Task UpdateAsync(QueueToken entity);
    Task DeleteAsync(long queueTokenId);

    // ---- Queue engine helpers ----

    // Runs the work inside one database transaction. If the work throws, everything is rolled back.
    Task<T> RunInTransactionAsync<T>(Func<Task<T>> work);

    // Locks one doctor's queue for one day (SQL Server UPDLOCK + HOLDLOCK) until the transaction ends,
    // and returns its tokens (tracked). A second check-in / call for the same queue waits here,
    // so token numbers never repeat and two people cannot call the same patient.
    Task<List<QueueToken>> LockQueueAsync(int doctorBranchDepartmentId, DateTime tokenDate);

    // One token without tracking (to find its doctor and day before locking the queue).
    Task<QueueToken?> GetReadOnlyAsync(long queueTokenId);

    // One token with patient, doctor, branch and department (read-only). Used by the token slip.
    Task<QueueToken?> GetDetailsAsync(long queueTokenId);

    // Adds a new token (saved by SaveAsync).
    void Add(QueueToken token);

    // The open (Waiting / Called / Skipped) or finished token of an appointment. Cancelled tokens are ignored.
    Task<QueueToken?> GetActiveForAppointmentAsync(long appointmentId);

    // appointmentId -> token, for many appointments at once (read-only). Cancelled tokens are ignored.
    Task<Dictionary<long, QueueToken>> GetActiveForAppointmentsAsync(IEnumerable<long> appointmentIds);

    // One doctor's queue for one day with patient names (read-only).
    Task<List<QueueToken>> GetQueueAsync(int doctorBranchDepartmentId, DateTime tokenDate);

    // All tokens of one day with doctor / branch / department (read-only). Used by the waiting-room display.
    Task<List<QueueToken>> GetDayAsync(DateTime tokenDate, int? branchId);

    // Walk-in tokens of one day (no appointment) with patient and doctor (read-only).
    Task<List<QueueToken>> GetWalkInsAsync(DateTime tokenDate, int? doctorBranchDepartmentId);

    // Save all tracked changes.
    Task SaveAsync();
}
