namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IConsultationFacade
{
    Task<Consultation?> GetByIdAsync(long consultationId);
    Task<IEnumerable<Consultation>> GetAllAsync();
    Task AddAsync(Consultation entity);
    Task UpdateAsync(Consultation entity);
    Task DeleteAsync(long consultationId);

    // ---- Consultation module (Task 8, FR-27 to FR-30) ----

    // Opens the consultation of a queue token. Makes a new one when the token is Called and has none yet;
    // otherwise returns the existing one. Walk-in tokens get a "WalkIn" visit appointment first.
    Task<ConsultationResult> OpenFromTokenAsync(long queueTokenId, string userId);

    // One consultation with notes (current + versions), vitals and token. Null = not found.
    Task<ConsultationDetails?> GetDetailsAsync(long consultationId);

    // Staff list. doctorUserId = only consultations of the doctor linked to that login.
    Task<List<Consultation>> SearchAsync(DateTime? date, string? status, string? doctorUserId);

    // Saves draft notes (InProgress only). noteType -> text. Empty text removes that draft note.
    Task<ConsultationResult> SaveDraftAsync(long consultationId, IDictionary<string, string?> notes, DateTime? followUpDate, string userId);

    // Adds one vitals row (InProgress only).
    Task<ConsultationResult> AddVitalsAsync(long consultationId, VitalInput input, string userId);

    // Locks all notes (Final) and ends the consultation. Also marks the queue token Done if it is still Called.
    Task<ConsultationResult> FinalizeAsync(long consultationId, string userId);

    // Amendment after finalize: old version is kept (Superseded), a new version is added, reason is audited.
    // baseNoteId = the version the user was looking at (null = no note yet). If someone amended it meanwhile, nothing is saved.
    Task<ConsultationResult> AmendAsync(long consultationId, string noteType, long? baseNoteId, string newContent, string reason, string userId, string? ipAddress);

    // Patient history timeline, newest first. Null = patient not found.
    Task<PatientHistory?> GetPatientHistoryAsync(int patientId);

    // True when this login is linked to a Doctor record (Doctor.UserId).
    Task<bool> IsLinkedDoctorAsync(string userId);
}
