using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IAppointmentWaitlistRepository
{
    Task<AppointmentWaitlist?> GetByIdAsync(long appointmentWaitlistId);
    Task<IEnumerable<AppointmentWaitlist>> GetAllAsync();
    Task AddAsync(AppointmentWaitlist entity);
    Task UpdateAsync(AppointmentWaitlist entity);
    Task DeleteAsync(long appointmentWaitlistId);

    // ---- Waitlist module (Task 26) ----

    // Rows with patient, doctor, branch and department names, oldest first (read-only).
    Task<List<AppointmentWaitlist>> SearchAsync(int? patientId, int? doctorBranchDepartmentId, IReadOnlyCollection<string>? statuses);

    // Locks the row until the transaction ends and returns its newest values (tracked).
    Task<AppointmentWaitlist?> LockAsync(long appointmentWaitlistId);

    // The held appointment that was made for this waitlist row (newest one, read-only).
    // reasonStart = first words of its first status history row.
    Task<Appointment?> GetOfferAsync(int patientId, string reasonStart);

    // Does the patient have a Confirmed appointment with this doctor assignment in these dates?
    Task<bool> HasConfirmedAsync(int patientId, int doctorBranchDepartmentId, DateTime fromDate, DateTime toDate);

    // Values allowed by the CHECK constraint on Status. null = the table has no such constraint.
    Task<List<string>?> GetAllowedStatusesAsync();
}
