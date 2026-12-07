using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IFeedbackRepository
{
    Task<Feedback?> GetByIdAsync(long feedbackId);
    Task<IEnumerable<Feedback>> GetAllAsync();
    Task AddAsync(Feedback entity);
    Task UpdateAsync(Feedback entity);
    Task DeleteAsync(long feedbackId);

    // ---- Patient feedback (Task 13, FR-60) ----

    // The patient's Completed appointments whose visit date is on or after "since", newest first,
    // with doctor, branch and department.
    Task<List<Appointment>> GetCompletedAppointmentsAsync(int patientId, DateTime since);

    // One of the patient's own appointments (null if it belongs to someone else).
    Task<Appointment?> GetPatientAppointmentAsync(int patientId, long appointmentId);

    // All feedback the patient gave, newest first.
    Task<List<Feedback>> GetByPatientAsync(int patientId);

    Task<bool> ExistsForAppointmentAsync(long appointmentId);

    // Adds rows (saved by SaveAsync).
    void Add(Feedback feedback);
    void Add(AuditLog auditLog);
    Task SaveAsync();
}
