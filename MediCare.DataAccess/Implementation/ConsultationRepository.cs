using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class ConsultationRepository : IConsultationRepository
{
    private readonly ApplicationDbContext _context;

    public ConsultationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Consultation?> GetByIdAsync(long consultationId)
    {
        return await _context.Set<Consultation>().FindAsync(consultationId);
    }

    public async Task<IEnumerable<Consultation>> GetAllAsync()
    {
        return await _context.Set<Consultation>().ToListAsync();
    }

    public async Task AddAsync(Consultation entity)
    {
        await _context.Set<Consultation>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Consultation entity)
    {
        _context.Set<Consultation>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long consultationId)
    {
        var entity = await _context.Set<Consultation>().FindAsync(consultationId);

        if (entity is not null)
        {
            _context.Set<Consultation>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- Consultation module (Task 8) ----------------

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

    public async Task<QueueToken?> LockTokenAsync(long queueTokenId)
    {
        return await _context.Set<QueueToken>()
            .FromSqlInterpolated($"SELECT * FROM QueueToken WITH (UPDLOCK, ROWLOCK) WHERE QueueTokenId = {queueTokenId}")
            .FirstOrDefaultAsync();
    }

    public async Task<Consultation?> GetByAppointmentAsync(long appointmentId)
    {
        return await _context.Set<Consultation>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.AppointmentId == appointmentId);
    }

    public async Task<Appointment?> GetAppointmentByNoAsync(string appointmentNo)
    {
        return await _context.Set<Appointment>()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AppointmentNo == appointmentNo);
    }

    public async Task<Consultation?> GetDetailsAsync(long consultationId)
    {
        return await WithDetails(_context.Set<Consultation>().AsNoTracking())
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.ConsultationId == consultationId);
    }

    public async Task<Consultation?> GetForUpdateAsync(long consultationId)
    {
        return await _context.Set<Consultation>()
            .Include(c => c.ClinicalNotes)
            .Include(c => c.Doctor)
            .FirstOrDefaultAsync(c => c.ConsultationId == consultationId);
    }

    public async Task<List<Consultation>> SearchAsync(DateTime? date, string? status, string? doctorUserId)
    {
        var query = _context.Set<Consultation>()
            .AsNoTracking()
            .Include(c => c.Patient)
            .Include(c => c.Doctor)
            .Include(c => c.Appointment)
                .ThenInclude(a => a.ScheduleSlot)
                    .ThenInclude(s => s.DoctorBranchDepartment)
                        .ThenInclude(d => d.BranchDepartment!)
                            .ThenInclude(bd => bd.Department)
            .AsQueryable();

        if (date.HasValue)
        {
            var from = date.Value.Date;
            var to = from.AddDays(1);
            query = query.Where(c => c.StartedAt >= from && c.StartedAt < to);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(c => c.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(doctorUserId))
        {
            query = query.Where(c => c.Doctor.UserId == doctorUserId);
        }

        return await query
            .OrderByDescending(c => c.StartedAt)
            .Take(500)
            .ToListAsync();
    }

    public async Task<List<Consultation>> GetPatientHistoryAsync(int patientId)
    {
        return await WithDetails(_context.Set<Consultation>().AsNoTracking())
            .AsSplitQuery()
            .Where(c => c.PatientId == patientId)
            .OrderByDescending(c => c.StartedAt)
            .ToListAsync();
    }

    public async Task<List<AuditLog>> GetNoteAuditsAsync(IEnumerable<long> clinicalNoteIds)
    {
        var ids = clinicalNoteIds.Select(id => id.ToString()).Distinct().ToList();

        if (ids.Count == 0)
        {
            return new List<AuditLog>();
        }

        return await _context.Set<AuditLog>()
            .AsNoTracking()
            .Where(a => a.EntityName == nameof(ClinicalNote) && a.EntityId != null && ids.Contains(a.EntityId))
            .ToListAsync();
    }

    public async Task<bool> SupersedeNoteAsync(long clinicalNoteId)
    {
        // One SQL statement: only one of two users amending at the same moment can win.
        var rows = await _context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ClinicalNote SET ApprovalStatus = 'Superseded' WHERE ClinicalNoteId = {clinicalNoteId} AND ApprovalStatus = 'Final'");

        return rows == 1;
    }

    public void Add(Consultation consultation) => _context.Set<Consultation>().Add(consultation);
    public void Add(Appointment appointment) => _context.Set<Appointment>().Add(appointment);
    public void Add(ClinicalNote note) => _context.Set<ClinicalNote>().Add(note);
    public void Add(VitalSign vitalSign) => _context.Set<VitalSign>().Add(vitalSign);
    public void Add(AuditLog auditLog) => _context.Set<AuditLog>().Add(auditLog);
    public void Remove(ClinicalNote note) => _context.Set<ClinicalNote>().Remove(note);

    public Task SaveAsync() => _context.SaveChangesAsync();

    private static IQueryable<Consultation> WithDetails(IQueryable<Consultation> query)
    {
        return query
            .Include(c => c.Patient)
            .Include(c => c.Doctor)
            .Include(c => c.Appointment)
                .ThenInclude(a => a.ScheduleSlot)
                    .ThenInclude(s => s.DoctorBranchDepartment)
                        .ThenInclude(d => d.BranchDepartment!)
                            .ThenInclude(bd => bd.Branch)
            .Include(c => c.Appointment)
                .ThenInclude(a => a.ScheduleSlot)
                    .ThenInclude(s => s.DoctorBranchDepartment)
                        .ThenInclude(d => d.BranchDepartment!)
                            .ThenInclude(bd => bd.Department)
            .Include(c => c.VitalSigns)
                .ThenInclude(v => v.RecordedByUser)
            .Include(c => c.ClinicalNotes)
                .ThenInclude(n => n.AuthorUser);
    }
}
