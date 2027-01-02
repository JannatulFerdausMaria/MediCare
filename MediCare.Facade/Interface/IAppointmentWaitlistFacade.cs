namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IAppointmentWaitlistFacade
{
    Task<AppointmentWaitlist?> GetByIdAsync(long appointmentWaitlistId);
    Task<IEnumerable<AppointmentWaitlist>> GetAllAsync();
    Task AddAsync(AppointmentWaitlist entity);
    Task UpdateAsync(AppointmentWaitlist entity);
    Task DeleteAsync(long appointmentWaitlistId);

    // ---- Waitlist module (Task 26) ----

    /// <summary>Puts a patient on the list. Only when the doctor has no free slot in these dates.</summary>
    Task<WaitlistResult> JoinAsync(int patientId, int doctorBranchDepartmentId, DateTime fromDate, DateTime toDate);

    /// <summary>
    /// Takes a request off the list. An open offer is declined, so the next patient gets the slot.
    /// ownerPatientId: pass the patient's id to check ownership.
    /// </summary>
    Task<WaitlistResult> LeaveAsync(long appointmentWaitlistId, string? userId, int? ownerPatientId);

    /// <summary>Takes the offered slot (Pending -> Confirmed).</summary>
    Task<AppointmentResult> AcceptAsync(long appointmentWaitlistId, string? userId, int ownerPatientId);

    /// <summary>Requests for the screens, with the place in the line and the open offer. Newest first.</summary>
    Task<List<WaitlistItem>> SearchAsync(int? patientId, int? doctorBranchDepartmentId, string? status);

    /// <summary>The open offer of the logged-in patient (for the banner), or null.</summary>
    Task<WaitlistItem?> GetOpenOfferAsync(string userId);
}
