using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Waitlist screens (Task 26, FR-18): join, leave, answer an offer, lists.
/// The offers themselves are made in AppointmentFacade.Waitlist.cs.
/// </summary>
public class AppointmentWaitlistFacade : IAppointmentWaitlistFacade
{
    private readonly IAppointmentWaitlistRepository _repository;
    private readonly IAppointmentFacade _appointments;
    private readonly IPatientRepository _patients;
    private readonly IDoctorBranchDepartmentRepository _assignments;
    private readonly ISystemSettingFacade _settings;

    public AppointmentWaitlistFacade(
        IAppointmentWaitlistRepository repository,
        IAppointmentFacade appointments,
        IPatientRepository patients,
        IDoctorBranchDepartmentRepository assignments,
        ISystemSettingFacade settings)
    {
        _repository = repository;
        _appointments = appointments;
        _patients = patients;
        _assignments = assignments;
        _settings = settings;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<AppointmentWaitlist?> GetByIdAsync(long appointmentWaitlistId) => _repository.GetByIdAsync(appointmentWaitlistId);
    public Task<IEnumerable<AppointmentWaitlist>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(AppointmentWaitlist entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(AppointmentWaitlist entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long appointmentWaitlistId) => _repository.DeleteAsync(appointmentWaitlistId);

    // ---------------- Join / leave / accept ----------------

    public async Task<WaitlistResult> JoinAsync(int patientId, int doctorBranchDepartmentId, DateTime fromDate, DateTime toDate)
    {
        if (!await _settings.GetBoolAsync(SettingKeys.WaitlistEnabled))
        {
            return WaitlistResult.Fail("The waitlist is turned off right now.");
        }

        var from = fromDate.Date;
        var to = toDate.Date;
        var today = DateTime.Today;
        var maxDaysAhead = await _settings.GetIntAsync(SettingKeys.AppointmentMaxBookingDaysAhead);

        if (from < today) return WaitlistResult.Fail("The first date cannot be in the past.");
        if (to < from) return WaitlistResult.Fail("The last date cannot be earlier than the first date.");

        var days = (to - from).Days + 1;

        if (days > WaitlistRules.MaxRangeDays)
        {
            return WaitlistResult.Fail($"Choose at most {WaitlistRules.MaxRangeDays} days.");
        }

        if (to > today.AddDays(maxDaysAhead))
        {
            return WaitlistResult.Fail($"You can choose dates at most {maxDaysAhead} days ahead.");
        }

        var patient = await _patients.GetByIdAsync(patientId);

        if (patient is null || !patient.IsActive)
        {
            return WaitlistResult.Fail("Patient not found or inactive.");
        }

        var assignment = (await _assignments.GetAllAsync())
            .FirstOrDefault(a => a.DoctorBranchDepartmentId == doctorBranchDepartmentId);

        if (assignment is null || !assignment.IsActive || !(assignment.Doctor?.IsActive ?? false))
        {
            return WaitlistResult.Fail("This doctor is not available for booking.");
        }

        var map = await WaitlistStatusMap.LoadAsync(_repository);
        var open = await _repository.SearchAsync(patientId, null, map.OpenDb);

        if (open.Any(w => w.DoctorBranchDepartmentId == doctorBranchDepartmentId &&
                          w.PreferredDateFrom.Date <= to && from <= w.PreferredDateTo.Date))
        {
            return WaitlistResult.Fail("Already on the waitlist of this doctor for these dates.");
        }

        if (open.Count >= WaitlistRules.MaxOpenPerPatient)
        {
            return WaitlistResult.Fail($"A patient can have at most {WaitlistRules.MaxOpenPerPatient} open waitlist requests.");
        }

        if (await _repository.HasConfirmedAsync(patientId, doctorBranchDepartmentId, from, to))
        {
            return WaitlistResult.Fail("There is already a confirmed appointment with this doctor in these dates.");
        }

        var slots = await _appointments.GetBookableSlotsAsync(doctorBranchDepartmentId, from, days);
        var free = slots.Where(s => s.CanBook).OrderBy(s => s.Date).ThenBy(s => s.StartTime).FirstOrDefault();

        if (free is not null)
        {
            return WaitlistResult.Fail(
                $"The doctor still has a free time on {free.Date:dd MMM yyyy} at {DateTime.Today.Add(free.StartTime):hh:mm tt}. Please book it directly.");
        }

        if (!slots.Any(s => !s.IsBlocked && !s.IsPast))
        {
            return WaitlistResult.Fail("The doctor does not sit on these dates. Please choose other dates.");
        }

        try
        {
            await _repository.AddAsync(new AppointmentWaitlist
            {
                PatientId = patientId,
                DoctorBranchDepartmentId = doctorBranchDepartmentId,
                PreferredDateFrom = from,
                PreferredDateTo = to,
                Status = map.ToDb(WaitlistStatus.Waiting),
                CreatedAt = DateTime.Now
            });
        }
        catch (DbUpdateException)
        {
            return WaitlistResult.Fail("Could not save the waitlist request. Please try again.");
        }

        return WaitlistResult.Ok();
    }

    public async Task<WaitlistResult> LeaveAsync(long appointmentWaitlistId, string? userId, int? ownerPatientId)
    {
        var map = await WaitlistStatusMap.LoadAsync(_repository);
        var entry = await _repository.GetByIdAsync(appointmentWaitlistId);

        if (entry is null || (ownerPatientId.HasValue && entry.PatientId != ownerPatientId.Value))
        {
            return WaitlistResult.Fail("Waitlist request not found.");
        }

        var status = map.FromDb(entry.Status);

        if (status == WaitlistStatus.Notified)
        {
            var offer = await _repository.GetOfferAsync(entry.PatientId, WaitlistRules.OfferReasonFor(appointmentWaitlistId));

            if (offer is null || offer.Status != AppointmentStatus.Pending)
            {
                return WaitlistResult.Fail("This offer is already answered or its time is over.");
            }

            // Cancelling the hold closes this request (Declined) and offers the slot to the next patient.
            var cancelled = await _appointments.CancelAsync(offer.AppointmentId, "Waitlist offer declined", userId, ownerPatientId);
            return cancelled.Success ? WaitlistResult.Ok() : WaitlistResult.Fail(cancelled.Error!);
        }

        if (status != WaitlistStatus.Waiting)
        {
            return WaitlistResult.Fail($"This request is already closed ({WaitlistStatus.Label(status)}).");
        }

        entry.Status = map.ToDb(WaitlistStatus.Cancelled);
        await _repository.UpdateAsync(entry);
        return WaitlistResult.Ok();
    }

    public async Task<AppointmentResult> AcceptAsync(long appointmentWaitlistId, string? userId, int ownerPatientId)
    {
        var entry = await _repository.GetByIdAsync(appointmentWaitlistId);

        if (entry is null || entry.PatientId != ownerPatientId)
        {
            return AppointmentResult.Fail("Waitlist request not found.");
        }

        var offer = await _repository.GetOfferAsync(ownerPatientId, WaitlistRules.OfferReasonFor(appointmentWaitlistId));

        return offer is null
            ? AppointmentResult.Fail("There is no slot offer for this request.")
            : await _appointments.ConfirmAsync(offer.AppointmentId, userId, ownerPatientId);
    }

    // ---------------- Lists ----------------

    public async Task<List<WaitlistItem>> SearchAsync(int? patientId, int? doctorBranchDepartmentId, string? status)
    {
        var map = await WaitlistStatusMap.LoadAsync(_repository);
        var rows = await _repository.SearchAsync(patientId, doctorBranchDepartmentId, null);

        // Everyone who waits now, to count the place in the line (a patient's own list does not have the others).
        var waiting = await _repository.SearchAsync(null, doctorBranchDepartmentId, new[] { map.ToDb(WaitlistStatus.Waiting) });

        var result = new List<WaitlistItem>();

        foreach (var row in rows.AsEnumerable().Reverse())
        {
            var item = new WaitlistItem { Entry = row, Status = map.FromDb(row.Status) };

            if (!string.IsNullOrEmpty(status) && item.Status != status) continue;

            if (item.Status == WaitlistStatus.Waiting)
            {
                item.Position = 1 + waiting.Count(w =>
                    w.DoctorBranchDepartmentId == row.DoctorBranchDepartmentId &&
                    w.PreferredDateFrom.Date <= row.PreferredDateTo.Date &&
                    row.PreferredDateFrom.Date <= w.PreferredDateTo.Date &&
                    (w.CreatedAt < row.CreatedAt ||
                     (w.CreatedAt == row.CreatedAt && w.AppointmentWaitlistId < row.AppointmentWaitlistId)));
            }
            else if (item.Status == WaitlistStatus.Notified)
            {
                item.Offer = await _repository.GetOfferAsync(row.PatientId, WaitlistRules.OfferReasonFor(row.AppointmentWaitlistId));
            }

            result.Add(item);

            if (result.Count >= 300) break;
        }

        return result;
    }

    public async Task<WaitlistItem?> GetOpenOfferAsync(string userId)
    {
        var patient = (await _patients.GetAllAsync()).FirstOrDefault(p => p.UserId == userId && p.IsActive);

        if (patient is null)
        {
            return null;
        }

        return (await SearchAsync(patient.PatientId, null, WaitlistStatus.Notified)).FirstOrDefault(i => i.HasOpenOffer);
    }
}
