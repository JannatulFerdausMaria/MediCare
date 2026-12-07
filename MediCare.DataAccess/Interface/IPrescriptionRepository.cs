using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IPrescriptionRepository
{
    Task<Prescription?> GetByIdAsync(long prescriptionId);
    Task<IEnumerable<Prescription>> GetAllAsync();
    Task AddAsync(Prescription entity);
    Task UpdateAsync(Prescription entity);
    Task DeleteAsync(long prescriptionId);

    // ---- Prescription module (Task 9) ----

    // Runs the work inside one database transaction. If the work throws, everything is rolled back.
    Task<T> RunInTransactionAsync<T>(Func<Task<T>> work);

    // Locks one consultation row (UPDLOCK) until the transaction ends, so two clicks on
    // "Write Prescription" cannot make two drafts.
    Task<Consultation?> LockConsultationAsync(long consultationId);

    // Locks one prescription row (UPDLOCK) until the transaction ends and returns it tracked, with its items.
    // Every change (add / remove item, finalize, revise) takes this lock first, so they never overlap.
    Task<Prescription?> LockForUpdateAsync(long prescriptionId);

    // One prescription with items, doctor, patient, consultation (notes, vitals, branch, department). Read-only.
    Task<Prescription?> GetDetailsAsync(long prescriptionId);

    // Prescriptions of one consultation (with items), newest first. Read-only.
    Task<List<Prescription>> GetByConsultationAsync(long consultationId);

    // Prescriptions of one patient (with items and doctor), newest first. Read-only.
    Task<List<Prescription>> GetByPatientAsync(int patientId, bool finalizedOnly);

    // Staff list. doctorUserId = only that doctor's prescriptions.
    Task<List<Prescription>> SearchAsync(DateTime? date, string? status, string? doctorUserId);

    // Finalized prescriptions of a patient still valid on 'today' (with items), except one id. Read-only.
    Task<List<Prescription>> GetActiveForPatientAsync(int patientId, DateTime today, long exceptPrescriptionId);

    // Current (not superseded) clinical notes of one type for all consultations of a patient, newest first.
    Task<List<ClinicalNote>> GetPatientNotesAsync(int patientId, string noteType);

    // Audit rows written for one prescription (finalize, cancel), newest first.
    Task<List<AuditLog>> GetAuditsAsync(long prescriptionId);

    // Adds / removes rows (saved by SaveAsync).
    void Add(Prescription prescription);
    void Add(PrescriptionItem item);
    void Add(AuditLog auditLog);
    void Remove(PrescriptionItem item);
    void Remove(Prescription prescription);

    // Save all tracked changes.
    Task SaveAsync();
}
