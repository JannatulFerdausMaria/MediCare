namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IPrescriptionFacade
{
    Task<Prescription?> GetByIdAsync(long prescriptionId);
    Task<IEnumerable<Prescription>> GetAllAsync();
    Task AddAsync(Prescription entity);
    Task UpdateAsync(Prescription entity);
    Task DeleteAsync(long prescriptionId);

    // ---- Prescription module (Task 9, FR-31, FR-32) ----

    // Opens the Draft prescription of a consultation, or makes a new Draft when there is none.
    Task<PrescriptionResult> StartAsync(long consultationId, string userId);

    // One prescription with items, allergies and fresh warnings. Null = not found.
    Task<PrescriptionDetails?> GetDetailsAsync(long prescriptionId);

    // Prescriptions of one consultation (with items), newest first.
    Task<List<Prescription>> GetForConsultationAsync(long consultationId);

    // Prescriptions of one patient, newest first. finalizedOnly = hide drafts (patient portal).
    Task<List<Prescription>> GetForPatientAsync(int patientId, bool finalizedOnly);

    // Staff list. doctorUserId = only prescriptions of the doctor linked to that login.
    Task<List<Prescription>> SearchAsync(DateTime? date, string? status, string? doctorUserId);

    // Drug allergies written in any consultation of the patient (newest first).
    Task<List<KnownAllergy>> GetKnownAllergiesAsync(int patientId);

    // Adds one medicine (Draft only). With warnings and confirm = false nothing is saved and NeedsConfirm is returned.
    Task<PrescriptionResult> AddItemAsync(long prescriptionId, PrescriptionItemInput input, bool confirmWarnings);

    // Removes one medicine (Draft only).
    Task<PrescriptionResult> RemoveItemAsync(long prescriptionId, long prescriptionItemId);

    // Saves advice and "valid until" (Draft only).
    Task<PrescriptionResult> SaveNotesAsync(long prescriptionId, string? notes, DateTime? validUntil);

    // Locks the prescription (Finalized). Needs at least one medicine. Warnings need confirm = true (logged in AuditLog).
    Task<PrescriptionResult> FinalizeAsync(long prescriptionId, bool confirmWarnings, string userId, string? ipAddress);

    // Deletes a Draft that was never finalized.
    Task<PrescriptionResult> DiscardDraftAsync(long prescriptionId, string userId);

    // Finalized -> Cancelled (reason in AuditLog) and a new Draft copy is made for the correction. Returns the new Draft.
    Task<PrescriptionResult> ReviseAsync(long prescriptionId, string reason, string userId, string? ipAddress);
}
