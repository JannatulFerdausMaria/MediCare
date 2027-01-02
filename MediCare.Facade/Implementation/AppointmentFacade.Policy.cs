using MediCare.Entities;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Appointment policies (Task 27): no-show (BR-07) and the follow-up fee (BR-08).
/// </summary>
public partial class AppointmentFacade
{
    public async Task<AppointmentResult> MarkNoShowAsync(long appointmentId, string staffUserId)
    {
        var queueError = await CheckedInErrorAsync(appointmentId, "marked as no-show");

        if (queueError is not null)
        {
            return AppointmentResult.Fail(queueError);
        }

        var grace = await _settings.GetIntAsync(SettingKeys.NoShowGraceMinutes);

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var appointment = await _repository.GetForUpdateAsync(appointmentId);

            if (appointment is null)
            {
                return AppointmentResult.Fail("Appointment not found.");
            }

            if (appointment.Status != AppointmentStatus.Confirmed)
            {
                return AppointmentResult.Fail($"Only a Confirmed appointment can be marked as no-show. Current status: {appointment.Status}.");
            }

            var slot = await _repository.LockSlotAsync(appointment.ScheduleSlotId);
            var from = slot!.SlotDate.Date.Add(slot.StartTime).AddMinutes(grace);

            if (now < from)
            {
                return AppointmentResult.Fail($"Please wait until {from:dd MMM yyyy hh:mm tt} ({grace} minutes after the appointment time).");
            }

            ChangeStatus(appointment, AppointmentStatus.NoShow, staffUserId, now, "Patient did not come");
            appointment.IsSlotReserved = false;

            await _repository.SaveAsync();
            return AppointmentResult.Ok(appointment);
        }));
    }

    public async Task<AppointmentResult> WaiveNoShowAsync(long appointmentId, string reason, string staffUserId)
    {
        reason = (reason ?? string.Empty).Trim();

        if (reason.Length == 0)
        {
            return AppointmentResult.Fail("Please write a reason.");
        }

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var appointment = await _repository.GetForUpdateAsync(appointmentId);

            if (appointment is null)
            {
                return AppointmentResult.Fail("Appointment not found.");
            }

            if (appointment.Status != AppointmentStatus.NoShow)
            {
                return AppointmentResult.Fail("This appointment is not a no-show.");
            }

            if (await _repository.CountHistoryAsync(appointmentId, AppointmentRules.NoShowWaivedReason) > 0)
            {
                return AppointmentResult.Fail("This no-show is already waived.");
            }

            var slot = await _repository.LockSlotAsync(appointment.ScheduleSlotId);
            var cameLate = slot is not null && slot.SlotDate.Date == now.Date;

            ChangeStatus(appointment, cameLate ? AppointmentStatus.Confirmed : AppointmentStatus.NoShow, staffUserId, now,
                         $"{AppointmentRules.NoShowWaivedReason} {reason}");
            appointment.IsSlotReserved = cameLate;

            await _repository.SaveAsync();
            return AppointmentResult.Ok(appointment);
        }));
    }

    public Task<int> CountNoShowsAsync(int patientId)
        => _repository.CountNoShowsAsync(patientId, DateTime.Today.AddDays(-AppointmentRules.NoShowPeriodDays),
                                         AppointmentRules.NoShowWaivedReason);

    // The fee that is saved on a new appointment. Later changes of the doctor's fee do not change it.
    private async Task<(decimal Fee, bool IsFollowUp)> FeeAsync(int patientId, Doctor doctor, DateTime visitDate)
    {
        var days = await _settings.GetIntAsync(SettingKeys.FollowUpFeeDays);
        var percent = await _settings.GetIntAsync(SettingKeys.FollowUpDiscountPercent);

        if (days <= 0 || percent <= 0 ||
            !await _repository.HadCompletedVisitAsync(patientId, doctor.DoctorId, visitDate.Date.AddDays(-days), visitDate))
        {
            return (doctor.ConsultationFee, false);
        }

        return (BillingCalculator.Money(doctor.ConsultationFee * (100 - percent) / 100), true);
    }
}
