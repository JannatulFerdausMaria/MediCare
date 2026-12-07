using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class PrescriptionRepository : IPrescriptionRepository
{
    private readonly ApplicationDbContext _context;

    public PrescriptionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Prescription?> GetByIdAsync(long prescriptionId)
    {
        return await _context.Set<Prescription>().FindAsync(prescriptionId);
    }

    public async Task<IEnumerable<Prescription>> GetAllAsync()
    {
        return await _context.Set<Prescription>().ToListAsync();
    }

    public async Task AddAsync(Prescription entity)
    {
        await _context.Set<Prescription>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Prescription entity)
    {
        _context.Set<Prescription>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long prescriptionId)
    {
        var entity = await _context.Set<Prescription>().FindAsync(prescriptionId);

        if (entity is not null)
        {
            _context.Set<Prescription>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- Prescription module (Task 9) ----------------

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

    public async Task<Consultation?> LockConsultationAsync(long consultationId)
    {
        return await _context.Set<Consultation>()
            .FromSqlInterpolated($"SELECT * FROM Consultation WITH (UPDLOCK, ROWLOCK) WHERE ConsultationId = {consultationId}")
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }

    public async Task<Prescription?> LockForUpdateAsync(long prescriptionId)
    {
        var prescription = await _context.Set<Prescription>()
            .FromSqlInterpolated($"SELECT * FROM Prescription WITH (UPDLOCK, ROWLOCK) WHERE PrescriptionId = {prescriptionId}")
            .FirstOrDefaultAsync();

        if (prescription is not null)
        {
            await _context.Entry(prescription).Collection(p => p.PrescriptionItems).LoadAsync();
            await _context.Entry(prescription).Reference(p => p.Doctor).LoadAsync();
        }

        return prescription;
    }

    public async Task<Prescription?> GetDetailsAsync(long prescriptionId)
    {
        return await _context.Set<Prescription>()
            .AsNoTracking()
            .Include(p => p.PrescriptionItems)
            .Include(p => p.Doctor)
            .Include(p => p.Patient)
            .Include(p => p.Consultation)
                .ThenInclude(c => c.ClinicalNotes)
            .Include(p => p.Consultation)
                .ThenInclude(c => c.VitalSigns)
            .Include(p => p.Consultation)
                .ThenInclude(c => c.Appointment)
                    .ThenInclude(a => a.ScheduleSlot)
                        .ThenInclude(s => s.DoctorBranchDepartment)
                            .ThenInclude(d => d.BranchDepartment!)
                                .ThenInclude(bd => bd.Branch)
            .Include(p => p.Consultation)
                .ThenInclude(c => c.Appointment)
                    .ThenInclude(a => a.ScheduleSlot)
                        .ThenInclude(s => s.DoctorBranchDepartment)
                            .ThenInclude(d => d.BranchDepartment!)
                                .ThenInclude(bd => bd.Department)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.PrescriptionId == prescriptionId);
    }

    public async Task<List<Prescription>> GetByConsultationAsync(long consultationId)
    {
        return await _context.Set<Prescription>()
            .AsNoTracking()
            .Include(p => p.PrescriptionItems)
            .Where(p => p.ConsultationId == consultationId)
            .OrderByDescending(p => p.PrescriptionId)
            .ToListAsync();
    }

    public async Task<List<Prescription>> GetByPatientAsync(int patientId, bool finalizedOnly)
    {
        var query = _context.Set<Prescription>()
            .AsNoTracking()
            .Include(p => p.PrescriptionItems)
            .Include(p => p.Doctor)
            .Where(p => p.PatientId == patientId);

        if (finalizedOnly)
        {
            // Patients see issued prescriptions (and the ones that were replaced later), never drafts.
            query = query.Where(p => p.Status != PrescriptionStatus.Draft);
        }

        return await query
            .OrderByDescending(p => p.IssuedAt)
            .ThenByDescending(p => p.PrescriptionId)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<List<Prescription>> SearchAsync(DateTime? date, string? status, string? doctorUserId)
    {
        var query = _context.Set<Prescription>()
            .AsNoTracking()
            .Include(p => p.Patient)
            .Include(p => p.Doctor)
            .Include(p => p.PrescriptionItems)
            .AsQueryable();

        if (date.HasValue)
        {
            var from = date.Value.Date;
            var to = from.AddDays(1);
            query = query.Where(p => p.IssuedAt >= from && p.IssuedAt < to);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(p => p.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(doctorUserId))
        {
            query = query.Where(p => p.Doctor.UserId == doctorUserId);
        }

        return await query
            .OrderByDescending(p => p.IssuedAt)
            .Take(500)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<List<Prescription>> GetActiveForPatientAsync(int patientId, DateTime today, long exceptPrescriptionId)
    {
        var day = today.Date;

        return await _context.Set<Prescription>()
            .AsNoTracking()
            .Include(p => p.PrescriptionItems)
            .Where(p => p.PatientId == patientId &&
                        p.PrescriptionId != exceptPrescriptionId &&
                        p.Status == PrescriptionStatus.Finalized &&
                        (p.ValidUntil == null || p.ValidUntil >= day))
            .OrderByDescending(p => p.IssuedAt)
            .ToListAsync();
    }

    public async Task<List<ClinicalNote>> GetPatientNotesAsync(int patientId, string noteType)
    {
        return await _context.Set<ClinicalNote>()
            .AsNoTracking()
            .Include(n => n.Consultation)
            .Where(n => n.Consultation.PatientId == patientId &&
                        n.NoteType == noteType &&
                        n.ApprovalStatus != ClinicalNoteStatus.Superseded)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<AuditLog>> GetAuditsAsync(long prescriptionId)
    {
        var id = prescriptionId.ToString();

        return await _context.Set<AuditLog>()
            .AsNoTracking()
            .Where(a => a.EntityName == nameof(Prescription) && a.EntityId == id)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public void Add(Prescription prescription) => _context.Set<Prescription>().Add(prescription);
    public void Add(PrescriptionItem item) => _context.Set<PrescriptionItem>().Add(item);
    public void Add(AuditLog auditLog) => _context.Set<AuditLog>().Add(auditLog);
    public void Remove(PrescriptionItem item) => _context.Set<PrescriptionItem>().Remove(item);
    public void Remove(Prescription prescription) => _context.Set<Prescription>().Remove(prescription);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
