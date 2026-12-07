namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IFeedbackFacade
{
    Task<Feedback?> GetByIdAsync(long feedbackId);
    Task<IEnumerable<Feedback>> GetAllAsync();
    Task AddAsync(Feedback entity);
    Task UpdateAsync(Feedback entity);
    Task DeleteAsync(long feedbackId);

    // ---- Patient feedback after a completed visit (Task 13, FR-60) ----

    // Completed visits still waiting for feedback, and the feedback already given.
    Task<PatientFeedbackPage> GetPatientPageAsync(int patientId);

    // One visit for the feedback form (null if it is not the patient's own appointment).
    Task<PatientFeedbackItem?> GetPatientItemAsync(int patientId, long appointmentId);

    // Saves the feedback. Only for the patient's own Completed appointment, once, within FeedbackRules.AllowedDays.
    Task<SimpleResult> GiveAsync(int patientId, long appointmentId, int rating, string? category, string? comment,
        string userId, string? ipAddress);
}
