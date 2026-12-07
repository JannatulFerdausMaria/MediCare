using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

/// <summary>
/// Read-only queries the notification job uses to find events that need a message (Task 12):
/// appointment status changes, upcoming appointments, payments, refunds and follow-up dates.
/// Everything is loaded without tracking.
/// </summary>
public interface INotificationEventRepository
{
    // Appointment status changes since the given time, with patient, doctor, branch and department.
    Task<List<AppointmentStatusHistory>> GetStatusChangesAsync(DateTime since);

    // Confirmed appointments that start between from and to.
    Task<List<Appointment>> GetConfirmedStartingAsync(DateTime from, DateTime to);

    // Successful payments verified since the given time, with invoice, patient and branch.
    Task<List<Payment>> GetSuccessfulPaymentsAsync(DateTime since);

    // Refunds completed since the given time.
    Task<List<Refund>> GetCompletedRefundsAsync(DateTime since);

    // Completed consultations with a follow-up date between fromDate and toDate (dates only).
    Task<List<Consultation>> GetFollowUpsAsync(DateTime fromDate, DateTime toDate);

    // True if the patient already booked again with the same doctor after the consultation (BR-25).
    Task<bool> HasFollowUpBookingAsync(int patientId, int doctorId, long consultationAppointmentId, DateTime afterDate);

    Task<Patient?> GetPatientAsync(int patientId);
}
