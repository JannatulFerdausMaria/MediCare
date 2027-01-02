using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Smart Appointment booking engine.
/// Rules:
///  - Slots come from the doctor's weekly schedule (minus holidays and approved leave).
///  - Booking locks the slot row inside a transaction, so a slot is never over-booked.
///  - A patient cannot have two active appointments at the same time.
///  - Online booking holds the slot for the "Booking hold time" setting (Task 15); unconfirmed holds expire.
///  - Task 15 settings: online booking on/off, hold minutes, days ahead, patient cancel / reschedule window.
///  - Every status change is written to AppointmentStatusHistory.
///  - Task 26: a freed slot goes to the waitlist first (see AppointmentFacade.Waitlist.cs).
/// </summary>
public partial class AppointmentFacade : IAppointmentFacade
{
    private readonly IAppointmentRepository _repository;
    private readonly IScheduleSlotRepository _slotRepository;
    private readonly IDoctorScheduleFacade _scheduleFacade;
    private readonly IDoctorBranchDepartmentRepository _assignmentRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IQueueTokenRepository _queueRepository;
    private readonly ISystemSettingFacade _settings;
    private readonly IAppointmentWaitlistRepository _waitlistRepository;

    public AppointmentFacade(
        IAppointmentRepository repository,
        IScheduleSlotRepository slotRepository,
        IDoctorScheduleFacade scheduleFacade,
        IDoctorBranchDepartmentRepository assignmentRepository,
        IPatientRepository patientRepository,
        IQueueTokenRepository queueRepository,
        ISystemSettingFacade settings,
        IAppointmentWaitlistRepository waitlistRepository)
    {
        _repository = repository;
        _slotRepository = slotRepository;
        _scheduleFacade = scheduleFacade;
        _assignmentRepository = assignmentRepository;
        _patientRepository = patientRepository;
        _queueRepository = queueRepository;
        _settings = settings;
        _waitlistRepository = waitlistRepository;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<Appointment?> GetByIdAsync(long appointmentId) => _repository.GetByIdAsync(appointmentId);
    public Task<IEnumerable<Appointment>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(Appointment entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(Appointment entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long appointmentId) => _repository.DeleteAsync(appointmentId);

    public Task<Appointment?> GetDetailsAsync(long appointmentId) => _repository.GetDetailsAsync(appointmentId);

    public Task<List<Appointment>> SearchAsync(int? patientId, DateTime? date, string? status, int? doctorBranchDepartmentId)
        => _repository.SearchAsync(patientId, date, status, doctorBranchDepartmentId);

    // ---------------- Slot generation ----------------

    public async Task<List<BookableSlot>> GetBookableSlotsAsync(int doctorBranchDepartmentId, DateTime fromDate, int days)
    {
        await ExpireOverdueHoldsAsync();
        return await LoadSlotsAsync(doctorBranchDepartmentId, fromDate, days);
    }

    private async Task<List<BookableSlot>> LoadSlotsAsync(int doctorBranchDepartmentId, DateTime fromDate, int days)
    {
        var now = DateTime.Now;
        var from = fromDate.Date < now.Date ? now.Date : fromDate.Date;
        days = Math.Clamp(days, 1, ScheduleRules.MaxPreviewDays);

        // Same calculation as the Slot Preview page (Task 4).
        var preview = await _scheduleFacade.GetSlotPreviewAsync(doctorBranchDepartmentId, from, days);

        if (preview.Count == 0)
        {
            return new List<BookableSlot>();
        }

        var to = from.AddDays(days - 1);

        // 1. Save missing slots to the ScheduleSlot table; update changed ones.
        var saved = await _slotRepository.GetByAssignmentInRangeAsync(doctorBranchDepartmentId, from, to);
        var newSlots = new List<ScheduleSlot>();

        foreach (var item in preview)
        {
            var slot = saved.FirstOrDefault(s => s.SlotDate.Date == item.Date && s.StartTime == item.StartTime);

            if (slot is null)
            {
                newSlots.Add(new ScheduleSlot
                {
                    DoctorBranchDepartmentId = doctorBranchDepartmentId,
                    SlotDate = item.Date,
                    StartTime = item.StartTime,
                    EndTime = item.EndTime,
                    Capacity = item.Capacity,
                    IsBlocked = item.IsBlocked,
                    CreatedAt = now
                });
            }
            else
            {
                // Schedule or leave changed after the slot was saved: keep the row up to date.
                slot.EndTime = item.EndTime;
                slot.Capacity = item.Capacity;
                slot.IsBlocked = item.IsBlocked;
            }
        }

        await _slotRepository.SaveSlotsAsync(newSlots);

        // 2. Reload (now every slot has an id) and count the booked places.
        saved = await _slotRepository.GetByAssignmentInRangeAsync(doctorBranchDepartmentId, from, to);
        var booked = await _repository.CountReservedAsync(saved.Select(s => s.ScheduleSlotId), now);

        var result = new List<BookableSlot>();

        foreach (var item in preview)
        {
            var slot = saved.FirstOrDefault(s => s.SlotDate.Date == item.Date && s.StartTime == item.StartTime);

            if (slot is null)
            {
                continue;
            }

            result.Add(new BookableSlot
            {
                ScheduleSlotId = slot.ScheduleSlotId,
                Date = item.Date,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                Capacity = item.Capacity,
                Booked = booked.TryGetValue(slot.ScheduleSlotId, out var count) ? count : 0,
                IsBlocked = item.IsBlocked,
                BlockReason = item.BlockReason,
                IsPast = item.Date.Add(item.StartTime) <= now
            });
        }

        return result;
    }

    // ---------------- Booking ----------------

    public async Task<AppointmentResult> HoldAsync(int patientId, long scheduleSlotId, string? userId)
    {
        // Task 15: feature switch. Reception booking (BookByStaffAsync) still works.
        if (!await _settings.GetBoolAsync(SettingKeys.AppointmentOnlineBookingEnabled))
        {
            return AppointmentResult.Fail("Online booking is turned off right now. Please call the hospital reception to book.");
        }

        return await BookAsync(patientId, scheduleSlotId, userId, byStaff: false);
    }

    public Task<AppointmentResult> BookByStaffAsync(int patientId, long scheduleSlotId, string staffUserId)
    {
        return BookAsync(patientId, scheduleSlotId, staffUserId, byStaff: true);
    }

    private async Task<AppointmentResult> BookAsync(int patientId, long scheduleSlotId, string? userId, bool byStaff)
    {
        await ExpireOverdueHoldsAsync();

        var patient = await _patientRepository.GetByIdAsync(patientId);

        if (patient is null || !patient.IsActive)
        {
            return AppointmentResult.Fail("Patient not found or inactive.");
        }

        var slotInfo = await _slotRepository.GetWithDetailsAsync(scheduleSlotId);

        if (slotInfo is null)
        {
            return AppointmentResult.Fail("Slot not found.");
        }

        var doctor = slotInfo.DoctorBranchDepartment?.Doctor;

        if (doctor is null || !doctor.IsActive || !(slotInfo.DoctorBranchDepartment?.IsActive ?? false))
        {
            return AppointmentResult.Fail("This doctor is not available for booking.");
        }

        var (fee, isFollowUp) = await FeeAsync(patientId, doctor, slotInfo.SlotDate);
        var holdMinutes = await _settings.GetIntAsync(SettingKeys.AppointmentHoldMinutes);
        var maxDaysAhead = await _settings.GetIntAsync(SettingKeys.AppointmentMaxBookingDaysAhead);

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;

            // Lock the slot. Another booking for this slot waits until we finish.
            var slot = await _repository.LockSlotAsync(scheduleSlotId);

            var error = await CheckSlotAsync(slot, patientId, null, now, maxDaysAhead);

            if (error is not null)
            {
                return AppointmentResult.Fail(error);
            }

            var status = byStaff ? AppointmentStatus.Confirmed : AppointmentStatus.Pending;

            var appointment = new Appointment
            {
                AppointmentNo = NewAppointmentNo(now),
                PatientId = patientId,
                ScheduleSlotId = scheduleSlotId,
                AppointmentType = AppointmentTypes.InPerson,
                Status = status,
                ConsultationFee = fee,
                PaymentRequired = false,
                ExpiresAt = byStaff ? null : now.AddMinutes(holdMinutes),
                IsSlotReserved = true,
                BookingSource = byStaff ? BookingSources.Reception : BookingSources.Website,
                BookedByUserId = userId,
                CreatedAt = now
            };

            AddHistory(appointment, null, status, userId, now,
                (byStaff ? "Booked at reception" : $"Slot held for {holdMinutes} minutes") + (isFollowUp ? " (follow-up fee)" : ""));

            await _repository.AddAsync(appointment);
            return AppointmentResult.Ok(appointment);
        }));
    }

    public async Task<AppointmentResult> ConfirmAsync(long appointmentId, string? userId, int? ownerPatientId)
    {
        var result = await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var appointment = await _repository.GetForUpdateAsync(appointmentId);

            if (appointment is null || (ownerPatientId.HasValue && appointment.PatientId != ownerPatientId.Value))
            {
                return AppointmentResult.Fail("Appointment not found.");
            }

            if (appointment.Status != AppointmentStatus.Pending)
            {
                return AppointmentResult.Fail($"Only a Pending appointment can be confirmed. Current status: {appointment.Status}.");
            }

            if (appointment.ExpiresAt.HasValue && appointment.ExpiresAt.Value <= now)
            {
                Expire(appointment, now);
                await _repository.SaveAsync();
                return AppointmentResult.Fail("Your hold time is over. The slot was released. Please book again.");
            }

            ChangeStatus(appointment, AppointmentStatus.Confirmed, userId, now, "Confirmed");
            appointment.ExpiresAt = null;

            await _repository.SaveAsync();
            return AppointmentResult.Ok(appointment);
        }));

        // A confirmed waitlist offer closes its request; a hold that was too late frees the slot.
        await TryProcessWaitlistAsync(null);
        return result;
    }

    public async Task<AppointmentResult> CancelAsync(long appointmentId, string reason, string? userId, int? ownerPatientId)
    {
        reason = (reason ?? string.Empty).Trim();

        if (reason.Length == 0)
        {
            return AppointmentResult.Fail("Please write a reason for cancelling.");
        }

        if (reason.Length > 500)
        {
            reason = reason[..500];
        }

        var queueError = await CheckedInErrorAsync(appointmentId, "cancelled");

        if (queueError is not null)
        {
            return AppointmentResult.Fail(queueError);
        }

        var cancelHours = ownerPatientId.HasValue ? await _settings.GetIntAsync(SettingKeys.AppointmentPatientCancelHours) : 0;

        var result = await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var appointment = await _repository.GetForUpdateAsync(appointmentId);

            if (appointment is null || (ownerPatientId.HasValue && appointment.PatientId != ownerPatientId.Value))
            {
                return AppointmentResult.Fail("Appointment not found.");
            }

            if (!AppointmentStatus.Active.Contains(appointment.Status))
            {
                return AppointmentResult.Fail($"This appointment is already {appointment.Status}.");
            }

            var slot = await _repository.LockSlotAsync(appointment.ScheduleSlotId);

            if (slot is not null && slot.SlotDate.Date.Add(slot.StartTime) <= now)
            {
                return AppointmentResult.Fail("The appointment time has already started. It cannot be cancelled.");
            }

            // Task 15: a patient can cancel online only until N hours before (a Pending hold can always be let go).
            if (slot is not null && appointment.Status == AppointmentStatus.Confirmed && InsideWindow(slot, now, cancelHours))
            {
                return AppointmentResult.Fail(WindowMessage("cancel", cancelHours));
            }

            ChangeStatus(appointment, AppointmentStatus.Cancelled, userId, now, reason);
            appointment.CancellationReason = reason;
            appointment.IsSlotReserved = false;
            appointment.ExpiresAt = null;

            await _repository.SaveAsync();
            return AppointmentResult.Ok(appointment);
        }));

        if (result.Success)
        {
            await TryProcessWaitlistAsync(null);
        }

        return result;
    }

    public async Task<AppointmentResult> RescheduleAsync(long appointmentId, long newScheduleSlotId, string? userId, int? ownerPatientId)
    {
        await ExpireOverdueHoldsAsync();

        var queueError = await CheckedInErrorAsync(appointmentId, "rescheduled");

        if (queueError is not null)
        {
            return AppointmentResult.Fail(queueError);
        }

        var cancelHours = ownerPatientId.HasValue ? await _settings.GetIntAsync(SettingKeys.AppointmentPatientCancelHours) : 0;
        var maxDaysAhead = await _settings.GetIntAsync(SettingKeys.AppointmentMaxBookingDaysAhead);
        var maxMoves = await _settings.GetIntAsync(SettingKeys.MaxPatientReschedules);

        var result = await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var appointment = await _repository.GetForUpdateAsync(appointmentId);

            if (appointment is null || (ownerPatientId.HasValue && appointment.PatientId != ownerPatientId.Value))
            {
                return AppointmentResult.Fail("Appointment not found.");
            }

            if (!AppointmentStatus.Active.Contains(appointment.Status))
            {
                return AppointmentResult.Fail($"A {appointment.Status} appointment cannot be rescheduled.");
            }

            // Task 27 (BR-03): online moves are limited. A hold that is not confirmed yet is not counted.
            if (ownerPatientId.HasValue && appointment.Status == AppointmentStatus.Confirmed &&
                await _repository.CountHistoryAsync(appointmentId, AppointmentRules.RescheduledReason) >= maxMoves)
            {
                return AppointmentResult.Fail(
                    $"You can move an appointment online at most {maxMoves} time(s). Please call the hospital reception.");
            }

            if (appointment.ScheduleSlotId == newScheduleSlotId)
            {
                return AppointmentResult.Fail("Please choose a different time.");
            }

            // Lock both slots, always smaller id first (avoids deadlock).
            var oldId = appointment.ScheduleSlotId;
            ScheduleSlot? oldSlot, newSlot;

            if (oldId < newScheduleSlotId)
            {
                oldSlot = await _repository.LockSlotAsync(oldId);
                newSlot = await _repository.LockSlotAsync(newScheduleSlotId);
            }
            else
            {
                newSlot = await _repository.LockSlotAsync(newScheduleSlotId);
                oldSlot = await _repository.LockSlotAsync(oldId);
            }

            if (oldSlot is null || oldSlot.SlotDate.Date.Add(oldSlot.StartTime) <= now)
            {
                return AppointmentResult.Fail("The appointment time has already started. It cannot be rescheduled.");
            }

            // Task 15: same window as cancel, for patients only.
            if (appointment.Status == AppointmentStatus.Confirmed && InsideWindow(oldSlot, now, cancelHours))
            {
                return AppointmentResult.Fail(WindowMessage("move", cancelHours));
            }

            if (newSlot is null || newSlot.DoctorBranchDepartmentId != oldSlot.DoctorBranchDepartmentId)
            {
                return AppointmentResult.Fail("You can only move the appointment to another time of the same doctor.");
            }

            var error = await CheckSlotAsync(newSlot, appointment.PatientId, appointment.AppointmentId, now, maxDaysAhead);

            if (error is not null)
            {
                return AppointmentResult.Fail(error);
            }

            appointment.ScheduleSlotId = newSlot.ScheduleSlotId;
            ChangeStatus(appointment, appointment.Status, userId, now,
                $"{(appointment.Status == AppointmentStatus.Confirmed ? AppointmentRules.RescheduledReason : "Hold moved from")} {Describe(oldSlot)} to {Describe(newSlot)}");

            await _repository.SaveAsync();
            return AppointmentResult.Ok(appointment);
        }));

        if (result.Success)
        {
            await TryProcessWaitlistAsync(null);
        }

        return result;
    }

    // ---------------- Expiry ----------------

    public async Task<int> ExpireOverdueHoldsAsync()
    {
        var count = await ExpireHoldsAsync();

        if (count > 0)
        {
            await TryProcessWaitlistAsync(null);
        }

        return count;
    }

    private async Task<int> ExpireHoldsAsync()
    {
        try
        {
            return await _repository.RunInTransactionAsync(async () =>
            {
                var now = DateTime.Now;
                var holds = await _repository.GetOverdueHoldsAsync(now);

                foreach (var appointment in holds)
                {
                    Expire(appointment, now);
                }

                if (holds.Count > 0)
                {
                    await _repository.SaveAsync();
                }

                return holds.Count;
            });
        }
        catch (DbUpdateException)
        {
            // Someone confirmed/cancelled one of these at the same moment. Try again next time.
            return 0;
        }
    }

    // ---------------- Helpers ----------------

    // Task 15: true when the appointment starts in less than "hours" from now (0 = no window).
    private static bool InsideWindow(ScheduleSlot slot, DateTime now, int hours)
        => hours > 0 && slot.SlotDate.Date.Add(slot.StartTime) < now.AddHours(hours);

    private static string WindowMessage(string action, int hours)
        => $"Online you can {action} an appointment only until {hours} hour(s) before it starts. Please call the hospital reception.";

    // Task 7: a patient who is already in the queue (has a token) must not be cancelled or moved.
    // Reception first cancels the token (Check-in screen), then the appointment can be changed.
    private async Task<string?> CheckedInErrorAsync(long appointmentId, string action)
    {
        var token = await _queueRepository.GetActiveForAppointmentAsync(appointmentId);

        if (token is null || !QueueStatus.Open.Contains(token.Status))
        {
            return null;
        }

        return $"The patient is already checked in (token #{token.TokenNumber}, {token.Status}). " +
               $"Cancel the token on the Check-in screen first, then the appointment can be {action}.";
    }

    // All booking checks for one slot. Returns an error message, or null if the slot is OK.
    private async Task<string?> CheckSlotAsync(ScheduleSlot? slot, int patientId, long? exceptAppointmentId, DateTime now, int maxDaysAhead)
    {
        if (slot is null)
        {
            return "Slot not found.";
        }

        if (slot.SlotDate.Date.Add(slot.StartTime) <= now)
        {
            return "This time has already passed. Please choose a later slot.";
        }

        if (slot.SlotDate.Date > now.Date.AddDays(maxDaysAhead))
        {
            return $"You can book at most {maxDaysAhead} days ahead.";
        }

        var assignment = await _assignmentRepository.GetByIdAsync(slot.DoctorBranchDepartmentId);

        if (assignment is null || !assignment.IsActive)
        {
            return "This doctor is not available for booking.";
        }

        // Check again with the current schedule, holidays and leave (they may have changed).
        var today = await _scheduleFacade.GetSlotPreviewAsync(slot.DoctorBranchDepartmentId, slot.SlotDate, 1);
        var current = today.FirstOrDefault(x => x.StartTime == slot.StartTime);

        if (current is null)
        {
            return "This slot is no longer in the doctor's schedule.";
        }

        if (current.IsBlocked || slot.IsBlocked)
        {
            return $"This slot is not available. {current.BlockReason}".Trim();
        }

        var booked = await _repository.CountReservedAsync(slot.ScheduleSlotId, now);

        if (booked >= current.Capacity)
        {
            return "Sorry, this slot is already full. Please choose another time.";
        }

        if (await _repository.PatientHasClashAsync(patientId, slot.SlotDate, slot.StartTime, slot.EndTime,
                                                   exceptAppointmentId, now))
        {
            return "The patient already has another appointment at this time.";
        }

        return null;
    }

    private static void ChangeStatus(Appointment appointment, string newStatus, string? userId, DateTime now, string reason)
    {
        AddHistory(appointment, appointment.Status, newStatus, userId, now, reason);
        appointment.Status = newStatus;
        appointment.UpdatedAt = now;
    }

    private static void Expire(Appointment appointment, DateTime now)
    {
        ChangeStatus(appointment, AppointmentStatus.Expired, null, now, "Hold time over (not confirmed)");
        appointment.IsSlotReserved = false;
    }

    private static void AddHistory(Appointment appointment, string? oldStatus, string newStatus,
                                   string? userId, DateTime now, string reason)
    {
        appointment.AppointmentStatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedByUserId = userId,
            ChangedAt = now,
            Reason = reason.Length > 500 ? reason[..500] : reason
        });
    }

    // Runs a booking action; turns database conflicts into a friendly message.
    private static async Task<AppointmentResult> SafeAsync(Func<Task<AppointmentResult>> action)
    {
        try
        {
            return await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            return AppointmentResult.Fail("This appointment was changed by someone else. Please reload and try again.");
        }
        catch (DbUpdateException)
        {
            return AppointmentResult.Fail("Could not save the booking. Please try again.");
        }
    }

    private static string NewAppointmentNo(DateTime now)
    {
        return $"APT-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
    }

    private static string Describe(ScheduleSlot slot)
    {
        return $"{slot.SlotDate:dd MMM yyyy} {DateTime.Today.Add(slot.StartTime):hh:mm tt}";
    }
}
