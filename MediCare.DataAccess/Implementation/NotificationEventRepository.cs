using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class NotificationEventRepository : INotificationEventRepository
{
    private readonly ApplicationDbContext _context;

    public NotificationEventRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Appointment with everything a message needs (patient, doctor, branch, department, time).
    private IQueryable<Appointment> Appointments() => _context.Appointments
        .AsNoTracking()
        .Include(a => a.Patient).ThenInclude(p => p.User)
        .Include(a => a.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment).ThenInclude(d => d!.Doctor)
        .Include(a => a.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment).ThenInclude(d => d!.BranchDepartment).ThenInclude(b => b!.Branch)
        .Include(a => a.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment).ThenInclude(d => d!.BranchDepartment).ThenInclude(b => b!.Department);

    public async Task<List<AppointmentStatusHistory>> GetStatusChangesAsync(DateTime since)
    {
        var changes = await _context.AppointmentStatusHistories
            .AsNoTracking()
            .Where(h => h.ChangedAt >= since &&
                        (h.NewStatus == AppointmentStatus.Confirmed || h.NewStatus == AppointmentStatus.Cancelled ||
                         // Task 26: a slot held for a waitlisted patient.
                         (h.NewStatus == AppointmentStatus.Pending && h.Reason != null &&
                          h.Reason.StartsWith(WaitlistRules.OfferReason))))
            .OrderBy(h => h.AppointmentStatusHistoryId)
            .ToListAsync();

        if (changes.Count == 0)
        {
            return changes;
        }

        var ids = changes.Select(h => h.AppointmentId).Distinct().ToList();
        var appointments = await Appointments()
            .Where(a => ids.Contains(a.AppointmentId))
            .AsSplitQuery()
            .ToDictionaryAsync(a => a.AppointmentId);

        foreach (var change in changes)
        {
            if (appointments.TryGetValue(change.AppointmentId, out var appointment))
            {
                change.Appointment = appointment;
            }
        }

        return changes.Where(h => h.Appointment is not null).ToList();
    }

    public async Task<List<Appointment>> GetConfirmedStartingAsync(DateTime from, DateTime to)
    {
        var fromDate = from.Date;
        var toDate = to.Date;

        // Filter by date in SQL, then by exact start time in memory (date + time are two columns).
        var list = await Appointments()
            .Where(a => a.Status == AppointmentStatus.Confirmed &&
                        a.ScheduleSlot.SlotDate >= fromDate && a.ScheduleSlot.SlotDate <= toDate)
            .AsSplitQuery()
            .ToListAsync();

        return list
            .Where(a => a.ScheduleSlot.SlotDate.Date.Add(a.ScheduleSlot.StartTime) > from &&
                        a.ScheduleSlot.SlotDate.Date.Add(a.ScheduleSlot.StartTime) <= to)
            .ToList();
    }

    public Task<List<Payment>> GetSuccessfulPaymentsAsync(DateTime since)
    {
        return _context.Payments
            .AsNoTracking()
            .Include(p => p.Invoice).ThenInclude(i => i.Patient).ThenInclude(p => p.User)
            .Include(p => p.Invoice).ThenInclude(i => i.Branch)
            .Where(p => p.Status == PaymentStatus.Successful && p.VerifiedAt != null && p.VerifiedAt >= since)
            // Task 18: money from an insurance claim gets its own "claim paid" message, not "payment received".
            .Where(p => p.PaymentMethod != PaymentMethod.Insurance)
            .OrderBy(p => p.PaymentId)
            .ToListAsync();
    }

    public Task<List<Refund>> GetCompletedRefundsAsync(DateTime since)
    {
        return _context.Refunds
            .AsNoTracking()
            .Include(r => r.Payment).ThenInclude(p => p.Invoice).ThenInclude(i => i.Patient).ThenInclude(p => p.User)
            .Include(r => r.Payment).ThenInclude(p => p.Invoice).ThenInclude(i => i.Branch)
            .Where(r => r.Status == RefundStatus.Completed && r.ApprovedAt != null && r.ApprovedAt >= since)
            .OrderBy(r => r.RefundId)
            .ToListAsync();
    }

    public Task<List<Consultation>> GetFollowUpsAsync(DateTime fromDate, DateTime toDate)
    {
        var from = fromDate.Date;
        var to = toDate.Date;

        return _context.Consultations
            .AsNoTracking()
            .Include(c => c.Patient).ThenInclude(p => p.User)
            .Include(c => c.Doctor)
            .Include(c => c.Appointment).ThenInclude(a => a.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment)
                .ThenInclude(d => d!.BranchDepartment).ThenInclude(b => b!.Branch)
            .Include(c => c.Appointment).ThenInclude(a => a.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment)
                .ThenInclude(d => d!.BranchDepartment).ThenInclude(b => b!.Department)
            .Where(c => c.Status == ConsultationStatus.Completed &&
                        c.FollowUpDate != null && c.FollowUpDate >= from && c.FollowUpDate <= to)
            .AsSplitQuery()
            .ToListAsync();
    }

    public Task<bool> HasFollowUpBookingAsync(int patientId, int doctorId, long consultationAppointmentId, DateTime afterDate)
    {
        var after = afterDate.Date;

        return _context.Appointments.AnyAsync(a =>
            a.PatientId == patientId &&
            a.AppointmentId != consultationAppointmentId &&
            a.ScheduleSlot.DoctorBranchDepartment!.DoctorId == doctorId &&
            a.ScheduleSlot.SlotDate > after &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed ||
             a.Status == AppointmentStatus.Completed));
    }

    public Task<Patient?> GetPatientAsync(int patientId)
    {
        return _context.Patients
            .AsNoTracking()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.PatientId == patientId);
    }
}
