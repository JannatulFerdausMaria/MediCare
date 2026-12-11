using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.DataAccess.Implementation;

public class RoleDashboardRepository : IRoleDashboardRepository
{
    private readonly ApplicationDbContext _context;

    public RoleDashboardRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<int?> FindDoctorIdAsync(string userId)
    {
        return _context.Doctors.AsNoTracking()
            .Where(d => d.UserId == userId && d.IsActive)
            .Select(d => (int?)d.DoctorId)
            .FirstOrDefaultAsync();
    }

    public Task<string?> GetDoctorNameAsync(int doctorId)
    {
        return _context.Doctors.AsNoTracking()
            .Where(d => d.DoctorId == doctorId)
            .Select(d => d.FullName)
            .FirstOrDefaultAsync();
    }

    public Task<List<int>> GetActiveBranchIdsAsync(string userId)
    {
        return _context.UserBranches.AsNoTracking()
            .Where(ub => ub.UserId == userId && ub.IsActive)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync();
    }

    public Task<List<string>> GetBranchNamesAsync(IReadOnlyCollection<int> branchIds)
    {
        var ids = branchIds.ToList();

        return _context.Branches.AsNoTracking()
            .Where(b => ids.Contains(b.BranchId))
            .OrderBy(b => b.BranchName)
            .Select(b => b.BranchName)
            .ToListAsync();
    }

    // ---------------- Appointments ----------------

    private IQueryable<Appointment> Appointments(DateTime day, IReadOnlyCollection<int>? branchIds, int? doctorId,
                                                 IReadOnlyCollection<string> statuses)
    {
        var from = day.Date;
        var to = from.AddDays(1);
        var statusList = statuses.ToList();

        var query = _context.Appointments.AsNoTracking()
            .Where(a => a.ScheduleSlot.SlotDate >= from && a.ScheduleSlot.SlotDate < to
                        && statusList.Contains(a.Status));

        if (doctorId.HasValue)
            query = query.Where(a => a.ScheduleSlot.DoctorBranchDepartment.DoctorId == doctorId.Value);

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(a => ids.Contains(a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId));
        }

        return query;
    }

    public Task<int> CountAppointmentsAsync(DateTime day, IReadOnlyCollection<int>? branchIds, int? doctorId,
                                            IReadOnlyCollection<string> statuses)
    {
        return Appointments(day, branchIds, doctorId, statuses).CountAsync();
    }

    public Task<List<DashboardAppointmentRow>> GetAppointmentsAsync(DateTime day, IReadOnlyCollection<int>? branchIds,
        int? doctorId, IReadOnlyCollection<string> statuses, int take)
    {
        return Appointments(day, branchIds, doctorId, statuses)
            .OrderBy(a => a.ScheduleSlot.StartTime)
            .Take(take)
            .Select(a => new DashboardAppointmentRow
            {
                AppointmentId = a.AppointmentId,
                AppointmentNo = a.AppointmentNo,
                PatientName = a.Patient.FullName,
                DoctorName = a.ScheduleSlot.DoctorBranchDepartment.Doctor!.FullName,
                StartTime = a.ScheduleSlot.StartTime,
                Status = a.Status
            })
            .ToListAsync();
    }

    // ---------------- Queue ----------------

    private IQueryable<QueueToken> Tokens(DateTime day, IReadOnlyCollection<int>? branchIds, int? doctorId)
    {
        var from = day.Date;
        var to = from.AddDays(1);

        var query = _context.QueueTokens.AsNoTracking()
            .Where(t => t.TokenDate >= from && t.TokenDate < to);

        if (doctorId.HasValue)
            query = query.Where(t => t.DoctorBranchDepartment.DoctorId == doctorId.Value);

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(t => ids.Contains(t.DoctorBranchDepartment.BranchDepartment!.BranchId));
        }

        return query;
    }

    public Task<Dictionary<string, int>> CountTokensByStatusAsync(DateTime day, IReadOnlyCollection<int>? branchIds, int? doctorId)
    {
        return Tokens(day, branchIds, doctorId)
            .GroupBy(t => t.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
    }

    public Task<List<DashboardQueueRow>> GetQueueAsync(DateTime day, IReadOnlyCollection<int>? branchIds, int? doctorId,
        IReadOnlyCollection<string> statuses, int take)
    {
        var statusList = statuses.ToList();

        return Tokens(day, branchIds, doctorId)
            .Where(t => statusList.Contains(t.Status))
            .OrderBy(t => t.TokenNumber)
            .Take(take)
            .Select(t => new DashboardQueueRow
            {
                QueueTokenId = t.QueueTokenId,
                TokenNumber = t.TokenNumber,
                PatientName = t.Patient.FullName,
                DoctorName = t.DoctorBranchDepartment.Doctor!.FullName,
                Priority = t.Priority,
                Status = t.Status
            })
            .ToListAsync();
    }

    // ---------------- Clinical ----------------

    public Task<int> CountConsultationsAsync(IReadOnlyCollection<int>? branchIds, int? doctorId, string status)
    {
        var query = _context.Consultations.AsNoTracking().Where(c => c.Status == status);

        if (doctorId.HasValue)
            query = query.Where(c => c.DoctorId == doctorId.Value);

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(c => ids.Contains(c.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId));
        }

        return query.CountAsync();
    }

    public Task<int> CountPendingReferralsToDoctorAsync(int doctorId, string status)
    {
        return _context.Referrals.AsNoTracking()
            .CountAsync(r => r.ToDoctorId == doctorId && r.Status == status);
    }

    // ---------------- Billing ----------------

    public Task<Dictionary<string, int>> CountInvoicesByStatusAsync(IReadOnlyCollection<int>? branchIds)
    {
        var query = _context.Invoices.AsNoTracking();

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(i => ids.Contains(i.BranchId));
        }

        return query
            .GroupBy(i => i.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
    }

    public async Task<(int Count, decimal Amount)> GetPaymentsAsync(DateTime day, IReadOnlyCollection<int>? branchIds, string successStatus)
    {
        var from = day.Date;
        var to = from.AddDays(1);

        var query = _context.Payments.AsNoTracking()
            .Where(p => p.Status == successStatus
                        && (p.PaidAt ?? p.CreatedAt) >= from && (p.PaidAt ?? p.CreatedAt) < to);

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(p => ids.Contains(p.Invoice.BranchId));
        }

        var count = await query.CountAsync();
        var amount = count == 0 ? 0m : await query.SumAsync(p => p.Amount);

        return (count, amount);
    }

    public Task<int> CountRefundsAsync(IReadOnlyCollection<int>? branchIds, string status)
    {
        var query = _context.Refunds.AsNoTracking().Where(r => r.Status == status);

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(r => ids.Contains(r.Payment.Invoice.BranchId));
        }

        return query.CountAsync();
    }

    public Task<int> CountClaimsAsync(IReadOnlyCollection<int>? branchIds, IReadOnlyCollection<string> statuses)
    {
        var statusList = statuses.ToList();
        var query = _context.InsuranceClaims.AsNoTracking().Where(c => statusList.Contains(c.Status));

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(c => ids.Contains(c.Invoice.BranchId));
        }

        return query.CountAsync();
    }

    // ---------------- Doctor leave ----------------

    public Task<int> CountLeaveRequestsAsync(IReadOnlyCollection<int>? branchIds, string status)
    {
        var query = _context.ScheduleExceptions.AsNoTracking().Where(e => e.Status == status);

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(e => ids.Contains(e.DoctorBranchDepartment.BranchDepartment!.BranchId));
        }

        return query.CountAsync();
    }
}
