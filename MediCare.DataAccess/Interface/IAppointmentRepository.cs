using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(long appointmentId);
    Task<IEnumerable<Appointment>> GetAllAsync();
    Task AddAsync(Appointment entity);
    Task UpdateAsync(Appointment entity);
    Task DeleteAsync(long appointmentId);

    // ---- Booking engine helpers ----

    // Runs the work inside one database transaction.
    // If the work throws, everything is rolled back.
    Task<T> RunInTransactionAsync<T>(Func<Task<T>> work);

    // Locks the slot row (SQL Server UPDLOCK) until the transaction ends.
    // A second booking for the same slot waits here, so the seat count is always correct.
    Task<ScheduleSlot?> LockSlotAsync(long scheduleSlotId);

    // Number of appointments that hold a place in the slot right now.
    Task<int> CountReservedAsync(long scheduleSlotId, DateTime now);

    // Reserved count for many slots at once: slotId -> count.
    Task<Dictionary<long, int>> CountReservedAsync(IEnumerable<long> scheduleSlotIds, DateTime now);

    // Does the patient already have an active appointment that overlaps this time?
    Task<bool> PatientHasClashAsync(int patientId, DateTime date, TimeSpan start, TimeSpan end,
                                    long? exceptAppointmentId, DateTime now);

    // Appointment row only, for changing status (tracked).
    Task<Appointment?> GetForUpdateAsync(long appointmentId);

    // Appointment with patient, doctor, branch, department and status history (read-only).
    Task<Appointment?> GetDetailsAsync(long appointmentId);

    // Filtered list for the screens (read-only).
    Task<List<Appointment>> SearchAsync(int? patientId, DateTime? date, string? status, int? doctorBranchDepartmentId);

    // Pending holds whose time is over (tracked).
    Task<List<Appointment>> GetOverdueHoldsAsync(DateTime now);

    // ---- Task 27 ----

    // How many times this appointment was moved (reasonStart = first words of its history rows).
    Task<int> CountHistoryAsync(long appointmentId, string reasonStart);

    // No-shows of the patient since a date, without the waived ones.
    Task<int> CountNoShowsAsync(int patientId, DateTime since, string waivedReasonStart);

    // Did the patient have a completed visit with this doctor between these dates?
    Task<bool> HadCompletedVisitAsync(int patientId, int doctorId, DateTime fromDate, DateTime toDate);

    // Save all tracked changes.
    Task SaveAsync();
}
