using Microsoft.EntityFrameworkCore;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

/// <summary>
/// Task 22 (FR-03): branch of a user and branch of a record (one small query each, no tracking).
/// </summary>
public class BranchAccessRepository : IBranchAccessRepository
{
    private readonly ApplicationDbContext _context;

    public BranchAccessRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<int>> GetUserBranchIdsAsync(string userId)
    {
        return _context.UserBranches.AsNoTracking()
            .Where(ub => ub.UserId == userId && ub.IsActive && ub.Branch.IsActive)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync();
    }

    public Task<List<int>> GetDoctorBranchIdsAsync(string userId)
    {
        return _context.DoctorBranchDepartments.AsNoTracking()
            .Where(d => d.IsActive && d.Doctor != null && d.Doctor.UserId == userId && d.BranchDepartment != null)
            .Select(d => d.BranchDepartment!.BranchId)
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

    public async Task<Dictionary<long, int>> GetBranchIdsAsync(string kind, IReadOnlyCollection<long> ids)
    {
        if (ids.Count == 0) return new Dictionary<long, int>();

        var list = ids.Distinct().ToList();
        var intIds = list.Where(i => i is >= int.MinValue and <= int.MaxValue).Select(i => (int)i).ToList();

        IQueryable<Row> query = kind switch
        {
            "Branch" => _context.Branches
                .Where(b => intIds.Contains(b.BranchId))
                .Select(b => new Row { Id = b.BranchId, BranchId = b.BranchId }),

            "Assignment" => _context.DoctorBranchDepartments
                .Where(d => intIds.Contains(d.DoctorBranchDepartmentId))
                .Select(d => new Row { Id = d.DoctorBranchDepartmentId, BranchId = d.BranchDepartment!.BranchId }),

            "DoctorSchedule" => _context.DoctorSchedules
                .Where(s => intIds.Contains(s.DoctorScheduleId))
                .Select(s => new Row { Id = s.DoctorScheduleId, BranchId = s.DoctorBranchDepartment.BranchDepartment!.BranchId }),

            "ScheduleException" => _context.ScheduleExceptions
                .Where(s => intIds.Contains(s.ScheduleExceptionId))
                .Select(s => new Row { Id = s.ScheduleExceptionId, BranchId = s.DoctorBranchDepartment.BranchDepartment!.BranchId }),

            "ScheduleSlot" => _context.ScheduleSlots
                .Where(s => list.Contains(s.ScheduleSlotId))
                .Select(s => new Row { Id = s.ScheduleSlotId, BranchId = s.DoctorBranchDepartment.BranchDepartment!.BranchId }),

            "Appointment" => _context.Appointments
                .Where(a => list.Contains(a.AppointmentId))
                .Select(a => new Row { Id = a.AppointmentId, BranchId = a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId }),

            "QueueToken" => _context.QueueTokens
                .Where(t => list.Contains(t.QueueTokenId))
                .Select(t => new Row { Id = t.QueueTokenId, BranchId = t.DoctorBranchDepartment.BranchDepartment!.BranchId }),

            "Consultation" => _context.Consultations
                .Where(c => list.Contains(c.ConsultationId))
                .Select(c => new Row { Id = c.ConsultationId, BranchId = c.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId }),

            "Prescription" => _context.Prescriptions
                .Where(p => list.Contains(p.PrescriptionId))
                .Select(p => new Row { Id = p.PrescriptionId, BranchId = p.Consultation.Appointment.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId }),

            "Invoice" => _context.Invoices
                .Where(i => list.Contains(i.InvoiceId))
                .Select(i => new Row { Id = i.InvoiceId, BranchId = i.BranchId }),

            "Payment" => _context.Payments
                .Where(p => list.Contains(p.PaymentId))
                .Select(p => new Row { Id = p.PaymentId, BranchId = p.Invoice.BranchId }),

            "Refund" => _context.Refunds
                .Where(r => list.Contains(r.RefundId))
                .Select(r => new Row { Id = r.RefundId, BranchId = r.Payment.Invoice.BranchId }),

            "BranchService" => _context.BranchServices
                .Where(s => intIds.Contains(s.BranchServiceId))
                .Select(s => new Row { Id = s.BranchServiceId, BranchId = s.BranchId }),

            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown branch record type.")
        };

        var rows = await query.AsNoTracking().ToListAsync();
        return rows.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First().BranchId);
    }

    private sealed class Row
    {
        public long Id { get; set; }
        public int BranchId { get; set; }
    }
}
