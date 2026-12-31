using System.Text.Json;
using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;

namespace MediCare.DataAccess.Implementation;

/// <summary>
/// Patient Management (Task 23). See IPatientManagementRepository.
/// </summary>
public class PatientManagementRepository : IPatientManagementRepository
{
    private readonly ApplicationDbContext _context;

    public PatientManagementRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Patient>> SearchAsync(string? text, bool? active, int take)
    {
        var query = _context.Patients.AsNoTracking().AsQueryable();

        if (active.HasValue)
            query = query.Where(p => p.IsActive == active.Value);

        text = (text ?? string.Empty).Trim();
        if (text.Length > 0)
        {
            query = query.Where(p => p.FullName.Contains(text) ||
                                     p.Phone.Contains(text) ||
                                     p.PatientNo.Contains(text) ||
                                     (p.Email != null && p.Email.Contains(text)));
        }

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.PatientId)
            .Take(take)
            .ToListAsync();
    }

    // Tracked, so a later SaveAsync / MergeAsync writes only the changed columns (and the audit log sees old values).
    public Task<Patient?> GetAsync(int patientId)
    {
        return _context.Patients.FirstOrDefaultAsync(p => p.PatientId == patientId);
    }

    public Task<Patient?> GetByNoAsync(string patientNo)
    {
        patientNo = (patientNo ?? string.Empty).Trim();
        return _context.Patients.FirstOrDefaultAsync(p => p.PatientNo == patientNo);
    }

    public async Task<List<PatientMatchRow>> FindCandidatesAsync(string phoneTail, string? email, string fullName,
                                                                 int? excludePatientId)
    {
        phoneTail = (phoneTail ?? string.Empty).Trim();
        email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        fullName = (fullName ?? string.Empty).Trim();

        var hasPhone = phoneTail.Length >= 6;   // too short = would match half the hospital

        var query = _context.Patients.AsNoTracking()
            .Where(p => p.IsActive &&
                        ((hasPhone && p.Phone.EndsWith(phoneTail)) ||
                         (email != null && p.Email == email) ||
                         (fullName != "" && p.FullName == fullName)));

        if (excludePatientId.HasValue)
            query = query.Where(p => p.PatientId != excludePatientId.Value);

        return await ToMatchRows(query).Take(50).ToListAsync();
    }

    public Task<List<PatientMatchRow>> GetActiveMatchRowsAsync()
    {
        return ToMatchRows(_context.Patients.AsNoTracking().Where(p => p.IsActive)).ToListAsync();
    }

    private static IQueryable<PatientMatchRow> ToMatchRows(IQueryable<Patient> query)
    {
        return query.Select(p => new PatientMatchRow
        {
            PatientId = p.PatientId,
            PatientNo = p.PatientNo,
            FullName = p.FullName,
            Phone = p.Phone,
            Email = p.Email,
            DateOfBirth = p.DateOfBirth,
            Gender = p.Gender,
            HasLogin = p.UserId != null,
            CreatedAt = p.CreatedAt
        });
    }

    public async Task<PatientLinkCounts> CountLinksAsync(int patientId)
    {
        // One query at a time: a DbContext cannot run two queries together.
        return new PatientLinkCounts
        {
            Appointments = await _context.Appointments.CountAsync(x => x.PatientId == patientId),
            Waitlist = await _context.AppointmentWaitlists.CountAsync(x => x.PatientId == patientId),
            QueueTokens = await _context.QueueTokens.CountAsync(x => x.PatientId == patientId),
            Consultations = await _context.Consultations.CountAsync(x => x.PatientId == patientId),
            Prescriptions = await _context.Prescriptions.CountAsync(x => x.PatientId == patientId),
            Referrals = await _context.Referrals.CountAsync(x => x.PatientId == patientId),
            Invoices = await _context.Invoices.CountAsync(x => x.PatientId == patientId),
            InsurancePolicies = await _context.InsurancePolicies.CountAsync(x => x.PatientId == patientId),
            Feedbacks = await _context.Feedbacks.CountAsync(x => x.PatientId == patientId),
            Notifications = await _context.Notifications.CountAsync(x => x.PatientId == patientId)
        };
    }

    public async Task<List<PatientVisitRow>> GetRecentVisitsAsync(int patientId, IReadOnlyCollection<int>? branchIds, int take)
    {
        var query = _context.Appointments.AsNoTracking().Where(a => a.PatientId == patientId);

        if (branchIds != null)
        {
            var ids = branchIds.ToList();
            query = query.Where(a => ids.Contains(a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId));
        }

        return await query
            .OrderByDescending(a => a.ScheduleSlot.SlotDate)
            .ThenByDescending(a => a.ScheduleSlot.StartTime)
            .Take(take)
            .Select(a => new PatientVisitRow
            {
                AppointmentId = a.AppointmentId,
                AppointmentNo = a.AppointmentNo,
                SlotDate = a.ScheduleSlot.SlotDate,
                StartTime = a.ScheduleSlot.StartTime,
                Status = a.Status,
                DoctorName = a.ScheduleSlot.DoctorBranchDepartment.Doctor!.FullName,
                DepartmentName = a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Department!.DepartmentName,
                BranchId = a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId,
                BranchName = a.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.Branch!.BranchName
            })
            .ToListAsync();
    }

    public async Task<bool> SaveAsync(Patient patient, byte[] rowVersion)
    {
        _context.Entry(patient).Property(p => p.RowVersion).OriginalValue = rowVersion;

        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task AddAsync(Patient patient)
    {
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();
    }

    public async Task<PatientLinkCounts?> MergeAsync(Patient keep, byte[] keepRowVersion, Patient duplicate,
                                                     byte[] duplicateRowVersion, bool moveLogin)
    {
        var keepId = keep.PatientId;
        var dupId = duplicate.PatientId;
        var userId = duplicate.UserId;

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            // 1) Save both rows first: the RowVersion check stops the merge if someone changed either one.
            _context.Entry(keep).Property(p => p.RowVersion).OriginalValue = keepRowVersion;
            _context.Entry(duplicate).Property(p => p.RowVersion).OriginalValue = duplicateRowVersion;

            duplicate.IsActive = false;
            duplicate.UpdatedAt = DateTime.UtcNow;
            keep.UpdatedAt = DateTime.UtcNow;
            if (moveLogin) duplicate.UserId = null;   // free the login before it is given to the kept record

            await _context.SaveChangesAsync();

            // 2) Move every record of the duplicate to the kept patient.
            var moved = new PatientLinkCounts
            {
                Appointments = await _context.Appointments.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                Waitlist = await _context.AppointmentWaitlists.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                QueueTokens = await _context.QueueTokens.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                Consultations = await _context.Consultations.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                Prescriptions = await _context.Prescriptions.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                Referrals = await _context.Referrals.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                Invoices = await _context.Invoices.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                InsurancePolicies = await _context.InsurancePolicies.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                Feedbacks = await _context.Feedbacks.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, keepId)),
                Notifications = await _context.Notifications.Where(x => x.PatientId == dupId)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, (int?)keepId))
            };

            // 3) The patient's login now opens the kept record.
            if (moveLogin && userId != null)
            {
                keep.UserId = userId;
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return moved;
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            return null;
        }
    }

    public async Task<int?> GetMergedIntoAsync(int patientId)
    {
        var id = patientId.ToString();

        var json = await _context.AuditLogs.AsNoTracking()
            .Where(a => a.EntityName == PatientAudit.EntityName && a.EntityId == id && a.Action == PatientAudit.MergedInto)
            .OrderByDescending(a => a.AuditLogId)
            .Select(a => a.NewValues)
            .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(json)) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var property in doc.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "KeptPatientId", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.TryGetInt32(out var keptId))
                {
                    return keptId;
                }
            }
        }
        catch (JsonException)
        {
            // Not our format: treat as not merged.
        }

        return null;
    }
}
