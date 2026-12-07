using Microsoft.EntityFrameworkCore;
using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class ReportRepository : IReportRepository
{
    private readonly ApplicationDbContext _context;

    public ReportRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // ------------------------------------------------------------------
    // Filter boxes
    // ------------------------------------------------------------------

    public Task<List<Branch>> GetBranchesAsync(IReadOnlyCollection<int>? branchIds)
    {
        var query = _context.Branches.AsNoTracking();

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(b => ids.Contains(b.BranchId));
        }

        return query.OrderBy(b => b.BranchName).ToListAsync();
    }

    public Task<List<Department>> GetDepartmentsAsync(IReadOnlyCollection<int>? branchIds)
    {
        var query = _context.Departments.AsNoTracking();

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(d => _context.BranchDepartments.Any(bd => bd.DepartmentId == d.DepartmentId && ids.Contains(bd.BranchId)));
        }

        return query.OrderBy(d => d.DepartmentName).ToListAsync();
    }

    public Task<List<Doctor>> GetDoctorsAsync(IReadOnlyCollection<int>? branchIds, int? departmentId)
    {
        var assignments = _context.DoctorBranchDepartments.AsNoTracking();

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            assignments = assignments.Where(a => ids.Contains(a.BranchDepartment!.BranchId));
        }

        if (departmentId.HasValue)
        {
            assignments = assignments.Where(a => a.BranchDepartment!.DepartmentId == departmentId.Value);
        }

        var doctorIds = assignments.Select(a => a.DoctorId);

        return _context.Doctors.AsNoTracking()
            .Where(d => doctorIds.Contains(d.DoctorId))
            .OrderBy(d => d.FullName)
            .ToListAsync();
    }

    // ------------------------------------------------------------------
    // Appointments
    // ------------------------------------------------------------------

    private static IQueryable<Appointment> ApplyScope(IQueryable<Appointment> query, ReportQuery r)
    {
        if (r.BranchIds is not null)
        {
            var ids = r.BranchIds.ToList();
            query = query.Where(a => ids.Contains(a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId));
        }

        if (r.DepartmentId.HasValue)
        {
            query = query.Where(a => a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.DepartmentId == r.DepartmentId.Value);
        }

        if (r.DoctorId.HasValue)
        {
            query = query.Where(a => a.ScheduleSlot.DoctorBranchDepartment.DoctorId == r.DoctorId.Value);
        }

        return query;
    }

    private static IQueryable<AppointmentRow> ToRows(IQueryable<Appointment> query) => query.Select(a => new AppointmentRow
    {
        AppointmentId = a.AppointmentId,
        AppointmentNo = a.AppointmentNo,
        SlotDate = a.ScheduleSlot.SlotDate,
        StartTime = a.ScheduleSlot.StartTime,
        Status = a.Status,
        AppointmentType = a.AppointmentType,
        BookingSource = a.BookingSource,
        ConsultationFee = a.ConsultationFee,
        CreatedAt = a.CreatedAt,
        PatientName = a.Patient.FullName,
        PatientNo = a.Patient.PatientNo,
        BranchId = a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId,
        BranchName = a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Branch!.BranchName,
        DepartmentId = a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.DepartmentId,
        DepartmentName = a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Department!.DepartmentName,
        DoctorId = a.ScheduleSlot.DoctorBranchDepartment.DoctorId,
        DoctorName = a.ScheduleSlot.DoctorBranchDepartment.Doctor!.FullName
    });

    public Task<List<AppointmentRow>> GetAppointmentsAsync(ReportQuery query)
    {
        var appointments = _context.Appointments.AsNoTracking()
            .Where(a => a.ScheduleSlot.SlotDate >= query.Start && a.ScheduleSlot.SlotDate < query.End);

        return ToRows(ApplyScope(appointments, query))
            .OrderBy(a => a.SlotDate).ThenBy(a => a.StartTime)
            .ToListAsync();
    }

    // ------------------------------------------------------------------
    // Money (BR-29: from finalized invoices and successful payments only)
    // ------------------------------------------------------------------

    public Task<List<InvoiceRow>> GetFinalizedInvoicesAsync(ReportQuery query, bool finalizedInPeriodOnly)
    {
        var finalized = InvoiceStatus.Finalized.ToList();

        var invoices = _context.Invoices.AsNoTracking()
            .Where(i => finalized.Contains(i.Status) && (i.FinalizedAt ?? i.IssuedAt) < query.End);

        if (finalizedInPeriodOnly)
        {
            invoices = invoices.Where(i => (i.FinalizedAt ?? i.IssuedAt) >= query.Start);
        }

        invoices = ScopeInvoices(invoices, query);

        return invoices
            .Select(i => new InvoiceRow
            {
                InvoiceId = i.InvoiceId,
                InvoiceNo = i.InvoiceNo,
                Status = i.Status,
                FinalizedAt = i.FinalizedAt ?? i.IssuedAt,
                PatientName = i.Patient.FullName,
                BranchId = i.BranchId,
                BranchName = i.Branch.BranchName,
                DepartmentId = i.Appointment == null ? null : i.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.DepartmentId,
                DepartmentName = i.Appointment == null ? null : i.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Department!.DepartmentName,
                DoctorId = i.Appointment == null ? null : i.Appointment.ScheduleSlot.DoctorBranchDepartment.DoctorId,
                DoctorName = i.Appointment == null ? null : i.Appointment.ScheduleSlot.DoctorBranchDepartment.Doctor!.FullName,
                Subtotal = i.Subtotal,
                Discount = i.DiscountAmount,
                Tax = i.TaxAmount,
                Total = i.TotalAmount,
                Paid = i.Payments
                    .Where(p => p.Status == PaymentStatus.Successful)
                    .Sum(p => (decimal?)p.Amount) ?? 0m,
                Refunded = i.Payments
                    .SelectMany(p => p.Refunds)
                    .Where(r => r.Status == RefundStatus.Completed)
                    .Sum(r => (decimal?)r.RefundAmount) ?? 0m
            })
            .OrderBy(i => i.FinalizedAt)
            .ToListAsync();
    }

    private static IQueryable<Invoice> ScopeInvoices(IQueryable<Invoice> invoices, ReportQuery query)
    {
        if (query.BranchIds is not null)
        {
            var ids = query.BranchIds.ToList();
            invoices = invoices.Where(i => ids.Contains(i.BranchId));
        }

        if (query.DepartmentId.HasValue)
        {
            invoices = invoices.Where(i => i.Appointment != null &&
                i.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.DepartmentId == query.DepartmentId.Value);
        }

        if (query.DoctorId.HasValue)
        {
            invoices = invoices.Where(i => i.Appointment != null &&
                i.Appointment.ScheduleSlot.DoctorBranchDepartment.DoctorId == query.DoctorId.Value);
        }

        return invoices;
    }

    public Task<List<MoneyRow>> GetPaymentsAsync(ReportQuery query)
    {
        // Payments of the invoices in scope (same filter as the invoices).
        var invoiceIds = ScopeInvoices(_context.Invoices.AsNoTracking(), query).Select(i => i.InvoiceId);

        return _context.Payments.AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Successful &&
                        (p.PaidAt ?? p.VerifiedAt ?? p.CreatedAt) >= query.Start &&
                        (p.PaidAt ?? p.VerifiedAt ?? p.CreatedAt) < query.End &&
                        invoiceIds.Contains(p.InvoiceId))
            .Select(p => new MoneyRow
            {
                Id = p.PaymentId,
                IsRefund = false,
                At = p.PaidAt ?? p.VerifiedAt ?? p.CreatedAt,
                Amount = p.Amount,
                Method = p.PaymentMethod,
                InvoiceNo = p.Invoice.InvoiceNo,
                PatientName = p.Invoice.Patient.FullName,
                BranchId = p.Invoice.BranchId,
                BranchName = p.Invoice.Branch.BranchName,
                DepartmentId = p.Invoice.Appointment == null ? null : p.Invoice.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.DepartmentId,
                DepartmentName = p.Invoice.Appointment == null ? null : p.Invoice.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Department!.DepartmentName,
                DoctorId = p.Invoice.Appointment == null ? null : p.Invoice.Appointment.ScheduleSlot.DoctorBranchDepartment.DoctorId,
                DoctorName = p.Invoice.Appointment == null ? null : p.Invoice.Appointment.ScheduleSlot.DoctorBranchDepartment.Doctor!.FullName
            })
            .OrderBy(p => p.At)
            .ToListAsync();
    }

    public Task<List<MoneyRow>> GetRefundsAsync(ReportQuery query)
    {
        var invoiceIds = ScopeInvoices(_context.Invoices.AsNoTracking(), query).Select(i => i.InvoiceId);

        return _context.Refunds.AsNoTracking()
            .Where(r => r.Status == RefundStatus.Completed &&
                        (r.ApprovedAt ?? r.RequestedAt) >= query.Start &&
                        (r.ApprovedAt ?? r.RequestedAt) < query.End &&
                        invoiceIds.Contains(r.Payment.InvoiceId))
            .Select(r => new MoneyRow
            {
                Id = r.RefundId,
                IsRefund = true,
                At = r.ApprovedAt ?? r.RequestedAt,
                Amount = r.RefundAmount,
                Method = r.Payment.PaymentMethod,
                InvoiceNo = r.Payment.Invoice.InvoiceNo,
                PatientName = r.Payment.Invoice.Patient.FullName,
                BranchId = r.Payment.Invoice.BranchId,
                BranchName = r.Payment.Invoice.Branch.BranchName,
                DepartmentId = r.Payment.Invoice.Appointment == null ? null : r.Payment.Invoice.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.DepartmentId,
                DepartmentName = r.Payment.Invoice.Appointment == null ? null : r.Payment.Invoice.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Department!.DepartmentName,
                DoctorId = r.Payment.Invoice.Appointment == null ? null : r.Payment.Invoice.Appointment.ScheduleSlot.DoctorBranchDepartment.DoctorId,
                DoctorName = r.Payment.Invoice.Appointment == null ? null : r.Payment.Invoice.Appointment.ScheduleSlot.DoctorBranchDepartment.Doctor!.FullName
            })
            .OrderBy(r => r.At)
            .ToListAsync();
    }

    // ------------------------------------------------------------------
    // Feedback
    // ------------------------------------------------------------------

    public Task<List<FeedbackRow>> GetFeedbackAsync(ReportQuery query, int? rating, string? category)
    {
        var feedback = _context.Feedbacks.AsNoTracking()
            .Where(f => f.CreatedAt >= query.Start && f.CreatedAt < query.End);

        if (query.BranchIds is not null)
        {
            var ids = query.BranchIds.ToList();
            feedback = feedback.Where(f => f.Appointment != null &&
                ids.Contains(f.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId));
        }

        if (query.DepartmentId.HasValue)
        {
            feedback = feedback.Where(f => f.Appointment != null &&
                f.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.DepartmentId == query.DepartmentId.Value);
        }

        if (query.DoctorId.HasValue)
        {
            feedback = feedback.Where(f => f.Appointment != null &&
                f.Appointment.ScheduleSlot.DoctorBranchDepartment.DoctorId == query.DoctorId.Value);
        }

        if (rating.HasValue)
        {
            var value = (byte)rating.Value;
            feedback = feedback.Where(f => f.Rating == value);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            feedback = feedback.Where(f => f.Category == category);
        }

        return feedback
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new FeedbackRow
            {
                FeedbackId = f.FeedbackId,
                CreatedAt = f.CreatedAt,
                Rating = f.Rating,
                Category = f.Category,
                Comment = f.Comment,
                PatientName = f.Patient.FullName,
                PatientNo = f.Patient.PatientNo,
                AppointmentNo = f.Appointment == null ? null : f.Appointment.AppointmentNo,
                VisitDate = f.Appointment == null ? null : f.Appointment.ScheduleSlot.SlotDate,
                BranchId = f.Appointment == null ? null : f.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId,
                BranchName = f.Appointment == null ? null : f.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Branch!.BranchName,
                DepartmentId = f.Appointment == null ? null : f.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.DepartmentId,
                DepartmentName = f.Appointment == null ? null : f.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Department!.DepartmentName,
                DoctorId = f.Appointment == null ? null : f.Appointment.ScheduleSlot.DoctorBranchDepartment.DoctorId,
                DoctorName = f.Appointment == null ? null : f.Appointment.ScheduleSlot.DoctorBranchDepartment.Doctor!.FullName
            })
            .ToListAsync();
    }

    // ------------------------------------------------------------------
    // Admin home dashboard
    // ------------------------------------------------------------------

    public async Task<AdminCounts> GetAdminCountsAsync(DateTime now)
    {
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var finalized = InvoiceStatus.Finalized.ToList();

        // One query at a time (a DbContext cannot run two queries together).
        var counts = new AdminCounts
        {
            ActivePatients = await _context.Patients.CountAsync(p => p.IsActive),
            ActiveDoctors = await _context.Doctors.CountAsync(d => d.IsActive),
            ActiveBranches = await _context.Branches.CountAsync(b => b.IsActive),
            TotalBranches = await _context.Branches.CountAsync(),
            TodayAppointments = await _context.Appointments.CountAsync(a =>
                a.ScheduleSlot.SlotDate >= today && a.ScheduleSlot.SlotDate < tomorrow &&
                a.Status != AppointmentStatus.Expired && a.Status != AppointmentStatus.Cancelled),
            TodayCompleted = await _context.Appointments.CountAsync(a =>
                a.ScheduleSlot.SlotDate >= today && a.ScheduleSlot.SlotDate < tomorrow &&
                a.Status == AppointmentStatus.Completed),
            PendingHolds = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
            UpcomingConfirmed = await _context.Appointments.CountAsync(a =>
                a.Status == AppointmentStatus.Confirmed && a.ScheduleSlot.SlotDate >= today),
            TodayRevenue = await _context.Invoices
                .Where(i => finalized.Contains(i.Status) && (i.FinalizedAt ?? i.IssuedAt) >= today && (i.FinalizedAt ?? i.IssuedAt) < tomorrow)
                .SumAsync(i => (decimal?)i.TotalAmount) ?? 0m,
            TodayCollection = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Successful &&
                            (p.PaidAt ?? p.VerifiedAt ?? p.CreatedAt) >= today && (p.PaidAt ?? p.VerifiedAt ?? p.CreatedAt) < tomorrow)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m,
            DiscountApprovals = await _context.Invoices.CountAsync(i => i.Status == InvoiceStatus.PendingApproval),
            RefundRequests = await _context.Refunds.CountAsync(r => r.Status == RefundStatus.Requested),
            FailedNotifications = await _context.Notifications.CountAsync(n => n.Status == NotificationStatus.Failed)
        };

        return counts;
    }

    public Task<List<AppointmentRow>> GetRecentAppointmentsAsync(int count)
    {
        return ToRows(_context.Appointments.AsNoTracking().OrderByDescending(a => a.CreatedAt).Take(count))
            .ToListAsync();
    }

    public Task<List<AuditLog>> GetRecentAuditAsync(int count)
    {
        return _context.AuditLogs.AsNoTracking()
            .OrderByDescending(a => a.AuditLogId)
            .Take(count)
            .ToListAsync();
    }

    // ------------------------------------------------------------------
    // Branch scope (UserBranch)
    // ------------------------------------------------------------------

    public Task<List<int>> GetActiveBranchIdsAsync(string userId)
    {
        return _context.UserBranches.AsNoTracking()
            .Where(ub => ub.UserId == userId && ub.IsActive)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync();
    }

    public Task<List<UserBranch>> GetUserBranchesAsync(IReadOnlyCollection<string> userIds)
    {
        var ids = userIds.ToList();

        return _context.UserBranches.AsNoTracking()
            .Include(ub => ub.Branch)
            .Where(ub => ids.Contains(ub.UserId) && ub.IsActive)
            .OrderBy(ub => ub.Branch.BranchName)
            .ToListAsync();
    }

    public Task<UserBranch?> FindUserBranchAsync(string userId, int branchId)
    {
        return _context.UserBranches.FirstOrDefaultAsync(ub => ub.UserId == userId && ub.BranchId == branchId);
    }

    public Task<bool> BranchExistsAsync(int branchId)
    {
        return _context.Branches.AnyAsync(b => b.BranchId == branchId);
    }

    public void Add(UserBranch userBranch) => _context.UserBranches.Add(userBranch);

    public void Add(AuditLog auditLog) => _context.AuditLogs.Add(auditLog);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
