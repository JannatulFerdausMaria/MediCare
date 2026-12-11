using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly ApplicationDbContext _context;

    public InvoiceRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Invoice?> GetByIdAsync(long invoiceId)
    {
        return await _context.Set<Invoice>().FindAsync(invoiceId);
    }

    public async Task<IEnumerable<Invoice>> GetAllAsync()
    {
        return await _context.Set<Invoice>().ToListAsync();
    }

    public async Task AddAsync(Invoice entity)
    {
        await _context.Set<Invoice>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Invoice entity)
    {
        _context.Set<Invoice>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long invoiceId)
    {
        var entity = await _context.Set<Invoice>().FindAsync(invoiceId);

        if (entity is not null)
        {
            _context.Set<Invoice>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- Billing & Invoice module (Task 10) ----------------

    public async Task<T> RunInTransactionAsync<T>(Func<Task<T>> work)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var result = await work();
            await transaction.CommitAsync();
            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<Appointment?> LockAppointmentAsync(long appointmentId)
    {
        return await _context.Set<Appointment>()
            .FromSqlInterpolated($"SELECT * FROM Appointment WITH (UPDLOCK, ROWLOCK) WHERE AppointmentId = {appointmentId}")
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }

    public async Task<Appointment?> GetAppointmentAsync(long appointmentId)
    {
        return await AppointmentQuery()
            .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);
    }

    public async Task<Consultation?> GetConsultationByAppointmentAsync(long appointmentId)
    {
        return await _context.Set<Consultation>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.AppointmentId == appointmentId);
    }

    public async Task<Invoice?> LockForUpdateAsync(long invoiceId)
    {
        var invoice = await _context.Set<Invoice>()
            .FromSqlInterpolated($"SELECT * FROM Invoice WITH (UPDLOCK, ROWLOCK) WHERE InvoiceId = {invoiceId}")
            .FirstOrDefaultAsync();

        if (invoice is not null)
        {
            await _context.Entry(invoice).Collection(i => i.InvoiceItems).LoadAsync();
            await _context.Entry(invoice).Collection(i => i.Payments).LoadAsync();

            foreach (var payment in invoice.Payments)
            {
                await _context.Entry(payment).Collection(p => p.Refunds).LoadAsync();
            }

            // Task 18: open insurance claims hold part of the balance (the patient pays only the rest).
            await _context.Entry(invoice).Collection(i => i.InsuranceClaims).LoadAsync();
        }

        return invoice;
    }

    public async Task LoadPolicyAsync(InsuranceClaim claim)
    {
        await _context.Entry(claim).Reference(c => c.InsurancePolicy).LoadAsync();
    }

    public async Task<Invoice?> GetDetailsAsync(long invoiceId)
    {
        return await _context.Set<Invoice>()
            .AsNoTracking()
            .Include(i => i.InvoiceItems)
            .Include(i => i.Patient)
            .Include(i => i.Branch)
            .Include(i => i.Consultation)
            .Include(i => i.Payments)
                .ThenInclude(p => p.Refunds)
                    .ThenInclude(r => r.RequestedByUser)
            .Include(i => i.Payments)
                .ThenInclude(p => p.Refunds)
                    .ThenInclude(r => r.ApprovedByUser)
            .Include(i => i.Appointment)
                .ThenInclude(a => a!.ScheduleSlot)
                    .ThenInclude(s => s.DoctorBranchDepartment)
                        .ThenInclude(d => d.Doctor)
            .Include(i => i.Appointment)
                .ThenInclude(a => a!.ScheduleSlot)
                    .ThenInclude(s => s.DoctorBranchDepartment)
                        .ThenInclude(d => d.BranchDepartment!)
                            .ThenInclude(bd => bd.Department)
            .Include(i => i.InsuranceClaims)                 // Task 18
                .ThenInclude(c => c.InsurancePolicy)
            .AsSplitQuery()
            .FirstOrDefaultAsync(i => i.InvoiceId == invoiceId);
    }

    public async Task<List<Invoice>> GetByAppointmentAsync(long appointmentId)
    {
        return await _context.Set<Invoice>()
            .AsNoTracking()
            .Where(i => i.AppointmentId == appointmentId)
            .OrderByDescending(i => i.InvoiceId)
            .ToListAsync();
    }

    public async Task<List<Invoice>> GetByPatientAsync(int patientId, bool finalizedOnly)
    {
        var query = _context.Set<Invoice>()
            .AsNoTracking()
            .Include(i => i.InvoiceItems)
            .Include(i => i.Branch)
            .Include(i => i.Payments)
                .ThenInclude(p => p.Refunds)
            .Include(i => i.InsuranceClaims)   // Task 18: the insurance part is not "due" for the patient
            .Where(i => i.PatientId == patientId);

        if (finalizedOnly)
        {
            // Patients see issued invoices (and issued ones that were cancelled later), never drafts.
            query = query.Where(i => i.FinalizedAt != null);
        }

        return await query
            .OrderByDescending(i => i.IssuedAt)
            .ThenByDescending(i => i.InvoiceId)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<List<Invoice>> SearchAsync(DateTime? date, string? status, string? text, int? branchId)
    {
        var query = _context.Set<Invoice>()
            .AsNoTracking()
            .Include(i => i.Patient)
            .Include(i => i.Branch)
            .AsQueryable();

        if (date.HasValue)
        {
            var from = date.Value.Date;
            var to = from.AddDays(1);
            query = query.Where(i => i.IssuedAt >= from && i.IssuedAt < to);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(i => i.Status == status);
        }

        if (branchId.HasValue)
        {
            query = query.Where(i => i.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            var t = text.Trim();
            query = query.Where(i => i.InvoiceNo.Contains(t) ||
                                     i.Patient.FullName.Contains(t) ||
                                     i.Patient.PatientNo.Contains(t) ||
                                     i.Patient.Phone.Contains(t));
        }

        return await query
            .OrderByDescending(i => i.InvoiceId)
            .Take(500)
            .ToListAsync();
    }

    public async Task<List<Appointment>> GetAppointmentsForBillingAsync(DateTime date, string[] statuses, int? branchId)
    {
        var day = date.Date;

        var query = AppointmentQuery()
            .Include(a => a.Invoices)
            .Where(a => a.ScheduleSlot.SlotDate == day && statuses.Contains(a.Status));

        if (branchId.HasValue)
        {
            query = query.Where(a => a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId == branchId.Value);
        }

        var list = await query.AsSplitQuery().ToListAsync();

        return list
            .OrderBy(a => a.ScheduleSlot.StartTime)
            .ThenBy(a => a.AppointmentId)
            .ToList();
    }

    public async Task<List<BranchService>> GetActiveServicesAsync(int branchId)
    {
        return await _context.Set<BranchService>()
            .AsNoTracking()
            .Where(s => s.BranchId == branchId && s.IsActive)
            .OrderBy(s => s.ServiceName)
            .ToListAsync();
    }

    public async Task<BranchService?> GetServiceAsync(int branchServiceId)
    {
        return await _context.Set<BranchService>()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.BranchServiceId == branchServiceId);
    }

    public async Task<Dictionary<string, string?>> GetSettingsAsync(string keyPrefix)
    {
        return await _context.Set<SystemSetting>()
            .AsNoTracking()
            .Where(s => s.IsActive && s.SettingKey.StartsWith(keyPrefix))
            .ToDictionaryAsync(s => s.SettingKey, s => s.SettingValue);
    }

    public async Task<List<AuditLog>> GetAuditsAsync(long invoiceId)
    {
        var id = invoiceId.ToString();

        return await _context.Set<AuditLog>()
            .AsNoTracking()
            .Where(a => a.EntityName == nameof(Invoice) && a.EntityId == id)
            .OrderByDescending(a => a.AuditLogId)
            .ToListAsync();
    }

    public void Add(Invoice invoice) => _context.Set<Invoice>().Add(invoice);

    public void Add(InvoiceItem item) => _context.Set<InvoiceItem>().Add(item);

    public void Add(AuditLog auditLog) => _context.Set<AuditLog>().Add(auditLog);

    public void Remove(InvoiceItem item) => _context.Set<InvoiceItem>().Remove(item);

    public Task SaveAsync() => _context.SaveChangesAsync();

    // Appointment with patient, doctor, branch, department (read-only).
    private IQueryable<Appointment> AppointmentQuery()
    {
        return _context.Set<Appointment>()
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.ScheduleSlot)
                .ThenInclude(s => s.DoctorBranchDepartment)
                    .ThenInclude(d => d.Doctor)
            .Include(a => a.ScheduleSlot)
                .ThenInclude(s => s.DoctorBranchDepartment)
                    .ThenInclude(d => d.BranchDepartment!)
                        .ThenInclude(bd => bd.Branch)
            .Include(a => a.ScheduleSlot)
                .ThenInclude(s => s.DoctorBranchDepartment)
                    .ThenInclude(d => d.BranchDepartment!)
                        .ThenInclude(bd => bd.Department);
    }
}
