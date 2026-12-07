using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IConsultationRepository
{
    Task<Consultation?> GetByIdAsync(long consultationId);
    Task<IEnumerable<Consultation>> GetAllAsync();
    Task AddAsync(Consultation entity);
    Task UpdateAsync(Consultation entity);
    Task DeleteAsync(long consultationId);

    // ---- Consultation module (Task 8) ----

    // Runs the work inside one database transaction. If the work throws, everything is rolled back.
    Task<T> RunInTransactionAsync<T>(Func<Task<T>> work);

    // Locks one queue token row (UPDLOCK) until the transaction ends, so two clicks on
    // "Open Consultation" for the same token cannot create two consultations.
    Task<QueueToken?> LockTokenAsync(long queueTokenId);

    // The consultation of an appointment (read-only), or null.
    Task<Consultation?> GetByAppointmentAsync(long appointmentId);

    // The walk-in visit appointment made for a queue token (by its AppointmentNo), or null.
    Task<Appointment?> GetAppointmentByNoAsync(string appointmentNo);

    // One consultation with patient, doctor, branch, department, vitals and all note versions (read-only).
    Task<Consultation?> GetDetailsAsync(long consultationId);

    // One consultation with its notes, tracked (for changes).
    Task<Consultation?> GetForUpdateAsync(long consultationId);

    // Consultations list for the staff screen (read-only). doctorUserId = only that doctor's.
    Task<List<Consultation>> SearchAsync(DateTime? date, string? status, string? doctorUserId);

    // All consultations of a patient, newest first, with vitals and all notes (read-only).
    Task<List<Consultation>> GetPatientHistoryAsync(int patientId);

    // Audit rows written for these clinical note ids (amendment reasons).
    Task<List<AuditLog>> GetNoteAuditsAsync(IEnumerable<long> clinicalNoteIds);

    // Marks a Final note as Superseded only if it is still Final.
    // Returns false when somebody else amended it first (nothing changed).
    Task<bool> SupersedeNoteAsync(long clinicalNoteId);

    // Adds rows (saved by SaveAsync).
    void Add(Consultation consultation);
    void Add(Appointment appointment);
    void Add(ClinicalNote note);
    void Add(VitalSign vitalSign);
    void Add(AuditLog auditLog);
    void Remove(ClinicalNote note);

    // Save all tracked changes.
    Task SaveAsync();
}
