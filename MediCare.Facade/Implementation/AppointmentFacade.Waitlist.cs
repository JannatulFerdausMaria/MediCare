using MediCare.Entities;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Waitlist engine (Task 26: FR-18, BR-04).
/// A freed slot is offered to the patient who waits longest for that doctor and date.
/// The offer is a normal Pending appointment (a hold), so the slot is reserved for that patient only
/// while the response time runs. Confirm = booked. Cancel or no answer = the next patient gets the offer.
/// </summary>
public partial class AppointmentFacade
{
    /// <summary>
    /// 1. Closes offers that were answered or timed out.  2. Closes requests whose dates are over.
    /// 3. Offers every free slot to the oldest matching request. Returns the number of new offers.
    /// Safe to run again at any time.
    /// </summary>
    public async Task<int> ProcessWaitlistAsync(int? doctorBranchDepartmentId = null)
    {
        var map = await WaitlistStatusMap.LoadAsync(_waitlistRepository);
        var open = await _waitlistRepository.SearchAsync(null, doctorBranchDepartmentId, map.OpenDb);

        if (open.Count == 0)
        {
            return 0;
        }

        var now = DateTime.Now;
        var waiting = new List<AppointmentWaitlist>();

        foreach (var entry in open)
        {
            var closedAs = await ClosedStatusAsync(entry, map, now);

            if (closedAs is not null)
            {
                await CloseWaitlistAsync(entry, closedAs, map);
            }
            else if (map.FromDb(entry.Status) == WaitlistStatus.Waiting)
            {
                waiting.Add(entry);
            }
        }

        if (waiting.Count == 0 || !await _settings.GetBoolAsync(SettingKeys.WaitlistEnabled))
        {
            return 0;
        }

        var minutes = await _settings.GetIntAsync(SettingKeys.WaitlistResponseMinutes);
        var maxDaysAhead = await _settings.GetIntAsync(SettingKeys.AppointmentMaxBookingDaysAhead);
        var offers = 0;

        foreach (var group in waiting.GroupBy(w => w.DoctorBranchDepartmentId))
        {
            var from = Later(group.Min(w => w.PreferredDateFrom.Date), now.Date);
            var to = Earlier(group.Max(w => w.PreferredDateTo.Date), now.Date.AddDays(maxDaysAhead));

            if (to < from) continue;

            var days = Math.Min((to - from).Days + 1, ScheduleRules.MaxPreviewDays);

            // The patient needs time to answer before the visit starts.
            var free = (await LoadSlotsAsync(group.Key, from, days))
                .Where(s => s.CanBook && s.Date.Add(s.StartTime) > now.AddMinutes(minutes))
                .OrderBy(s => s.Date).ThenBy(s => s.StartTime)
                .ToList();

            if (free.Count == 0) continue;

            // Oldest request first.
            foreach (var entry in group.OrderBy(w => w.CreatedAt).ThenBy(w => w.AppointmentWaitlistId))
            {
                foreach (var slot in free.Where(s => s.Remaining > 0 &&
                                                     s.Date >= entry.PreferredDateFrom.Date &&
                                                     s.Date <= entry.PreferredDateTo.Date).ToList())
                {
                    var result = await OfferSlotAsync(entry, slot.ScheduleSlotId, minutes, maxDaysAhead, map);

                    if (result.Success)
                    {
                        slot.Booked++;
                        offers++;
                        break;
                    }
                }
            }
        }

        return offers;
    }

    // Used after cancel / reschedule / expiry. The main work is already saved, so a waitlist problem
    // must not show an error to the user. The background job tries again every minute and logs the error.
    private async Task TryProcessWaitlistAsync(int? doctorBranchDepartmentId)
    {
        try
        {
            await ProcessWaitlistAsync(doctorBranchDepartmentId);
        }
        catch (Exception)
        {
        }
    }

    // New status for a request that is finished, or null when it is still open.
    private async Task<string?> ClosedStatusAsync(AppointmentWaitlist entry, WaitlistStatusMap map, DateTime now)
    {
        if (map.FromDb(entry.Status) == WaitlistStatus.Notified)
        {
            var offer = await _waitlistRepository.GetOfferAsync(entry.PatientId,
                WaitlistRules.OfferReasonFor(entry.AppointmentWaitlistId));

            return offer?.Status switch
            {
                AppointmentStatus.Pending => null,
                AppointmentStatus.Confirmed or AppointmentStatus.Completed or AppointmentStatus.NoShow => WaitlistStatus.Booked,
                AppointmentStatus.Cancelled => WaitlistStatus.Declined,
                _ => WaitlistStatus.Expired
            };
        }

        if (entry.PreferredDateTo.Date < now.Date)
        {
            return WaitlistStatus.Expired;
        }

        // The patient got an appointment with this doctor in another way.
        return await _waitlistRepository.HasConfirmedAsync(entry.PatientId, entry.DoctorBranchDepartmentId,
                                                           entry.PreferredDateFrom, entry.PreferredDateTo)
            ? WaitlistStatus.Booked
            : null;
    }

    private Task<bool> CloseWaitlistAsync(AppointmentWaitlist entry, string status, WaitlistStatusMap map)
    {
        return _repository.RunInTransactionAsync(async () =>
        {
            var row = await _waitlistRepository.LockAsync(entry.AppointmentWaitlistId);

            // Changed by someone else in the meantime: leave it.
            if (row is null || row.Status != entry.Status)
            {
                return false;
            }

            row.Status = map.ToDb(status);
            await _repository.SaveAsync();
            return true;
        });
    }

    // Holds one slot for one waiting patient, in one transaction.
    private async Task<AppointmentResult> OfferSlotAsync(AppointmentWaitlist entry, long scheduleSlotId, int minutes,
                                                         int maxDaysAhead, WaitlistStatusMap map)
    {
        var slotInfo = await _slotRepository.GetWithDetailsAsync(scheduleSlotId);
        var doctor = slotInfo?.DoctorBranchDepartment?.Doctor;

        if (doctor is null || !doctor.IsActive || entry.Patient is null || !entry.Patient.IsActive)
        {
            return AppointmentResult.Fail("Doctor or patient is not active.");
        }

        var (fee, _) = await FeeAsync(entry.PatientId, doctor, slotInfo!.SlotDate);

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var row = await _waitlistRepository.LockAsync(entry.AppointmentWaitlistId);

            if (row is null || map.FromDb(row.Status) != WaitlistStatus.Waiting)
            {
                return AppointmentResult.Fail("This request is not waiting any more.");
            }

            var now = DateTime.Now;
            var slot = await _repository.LockSlotAsync(scheduleSlotId);
            var error = await CheckSlotAsync(slot, entry.PatientId, null, now, maxDaysAhead);

            if (error is not null)
            {
                return AppointmentResult.Fail(error);
            }

            var deadline = now.AddMinutes(minutes);

            var appointment = new Appointment
            {
                AppointmentNo = NewAppointmentNo(now),
                PatientId = entry.PatientId,
                ScheduleSlotId = scheduleSlotId,
                AppointmentType = AppointmentTypes.InPerson,
                Status = AppointmentStatus.Pending,
                ConsultationFee = fee,
                PaymentRequired = false,
                ExpiresAt = deadline,
                IsSlotReserved = true,
                BookingSource = BookingSources.Website,
                BookedByUserId = null,
                CreatedAt = now
            };

            AddHistory(appointment, null, AppointmentStatus.Pending, null, now,
                $"{WaitlistRules.OfferReasonFor(entry.AppointmentWaitlistId)} slot held for {minutes} minutes");

            row.Status = map.ToDb(WaitlistStatus.Notified);
            row.NotifiedAt = now;
            row.ResponseDeadline = deadline;

            await _repository.AddAsync(appointment);
            return AppointmentResult.Ok(appointment);
        }));
    }

    private static DateTime Later(DateTime a, DateTime b) => a > b ? a : b;
    private static DateTime Earlier(DateTime a, DateTime b) => a < b ? a : b;
}
