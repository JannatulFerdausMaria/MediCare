namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface IAppointmentFacade
{
    Task<Appointment?> GetByIdAsync(long appointmentId);
    Task<IEnumerable<Appointment>> GetAllAsync();
    Task AddAsync(Appointment entity);
    Task UpdateAsync(Appointment entity);
    Task DeleteAsync(long appointmentId);

    /// <summary>
    /// Creates the real ScheduleSlot rows from the weekly schedule (if missing)
    /// and returns them with the number of places left.
    /// </summary>
    Task<List<BookableSlot>> GetBookableSlotsAsync(int doctorBranchDepartmentId, DateTime fromDate, int days);

    /// <summary>
    /// Patient books online: the slot is HELD (status Pending) for a few minutes.
    /// The patient must confirm before ExpiresAt.
    /// </summary>
    Task<AppointmentResult> HoldAsync(int patientId, long scheduleSlotId, string? userId);

    /// <summary>
    /// Receptionist/Admin books for a patient: confirmed at once.
    /// </summary>
    Task<AppointmentResult> BookByStaffAsync(int patientId, long scheduleSlotId, string staffUserId);

    /// <summary>Pending (held) -> Confirmed. ownerPatientId: pass the patient's id to check ownership.</summary>
    Task<AppointmentResult> ConfirmAsync(long appointmentId, string? userId, int? ownerPatientId);

    /// <summary>Pending/Confirmed -> Cancelled. The place in the slot is released.</summary>
    Task<AppointmentResult> CancelAsync(long appointmentId, string reason, string? userId, int? ownerPatientId);

    /// <summary>Moves the appointment to another slot of the same doctor, in one transaction.</summary>
    Task<AppointmentResult> RescheduleAsync(long appointmentId, long newScheduleSlotId, string? userId, int? ownerPatientId);

    /// <summary>Marks Pending holds whose time is over as Expired. Returns how many.</summary>
    Task<int> ExpireOverdueHoldsAsync();

    /// <summary>
    /// Task 26 (BR-04): closes finished waitlist requests and offers free slots to the next patients.
    /// Runs by itself after cancel, reschedule and expiry, and every minute in the background.
    /// Returns the number of new offers.
    /// </summary>
    Task<int> ProcessWaitlistAsync(int? doctorBranchDepartmentId = null);

    /// <summary>Task 27 (BR-07): Confirmed -> NoShow. Only after the waiting time and only when the patient did not check in.</summary>
    Task<AppointmentResult> MarkNoShowAsync(long appointmentId, string staffUserId);

    /// <summary>
    /// Staff forgive a no-show, with a reason. It is not counted any more.
    /// On the same day the appointment is Confirmed again, so a late patient can check in.
    /// </summary>
    Task<AppointmentResult> WaiveNoShowAsync(long appointmentId, string reason, string staffUserId);

    /// <summary>No-shows of the last 90 days that were not waived.</summary>
    Task<int> CountNoShowsAsync(int patientId);

    Task<Appointment?> GetDetailsAsync(long appointmentId);
    Task<List<Appointment>> SearchAsync(int? patientId, DateTime? date, string? status, int? doctorBranchDepartmentId);
}
