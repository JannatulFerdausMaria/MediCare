using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class ReferralRepository : IReferralRepository
{
    private readonly ApplicationDbContext _context;

    public ReferralRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Referral?> GetByIdAsync(long referralId)
    {
        return await _context.Set<Referral>().FindAsync(referralId);
    }

    public async Task<IEnumerable<Referral>> GetAllAsync()
    {
        return await _context.Set<Referral>().ToListAsync();
    }

    public async Task AddAsync(Referral entity)
    {
        await _context.Set<Referral>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Referral entity)
    {
        _context.Set<Referral>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long referralId)
    {
        var entity = await _context.Set<Referral>().FindAsync(referralId);

        if (entity is not null)
        {
            _context.Set<Referral>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ------------------------------------------------------------------ Referral module (Task 17)

    // Everything the screens show about a referral.
    private IQueryable<Referral> WithDetails() => _context.Referrals
        .Include(r => r.Patient)
        .Include(r => r.FromDoctor)
        .Include(r => r.ToDoctor)
        .Include(r => r.Consultation)
        .Include(r => r.FromDoctorBranchDepartment!).ThenInclude(a => a.BranchDepartment!).ThenInclude(bd => bd.Branch)
        .Include(r => r.FromDoctorBranchDepartment!).ThenInclude(a => a.BranchDepartment!).ThenInclude(bd => bd.Department)
        .Include(r => r.ToDoctorBranchDepartment!).ThenInclude(a => a.BranchDepartment!).ThenInclude(bd => bd.Branch)
        .Include(r => r.ToDoctorBranchDepartment!).ThenInclude(a => a.BranchDepartment!).ThenInclude(bd => bd.Department)
        .AsSplitQuery();

    public Task<Referral?> GetDetailsAsync(long referralId)
    {
        return WithDetails().AsNoTracking().FirstOrDefaultAsync(r => r.ReferralId == referralId);
    }

    public Task<Referral?> GetForUpdateAsync(long referralId)
    {
        return WithDetails().FirstOrDefaultAsync(r => r.ReferralId == referralId);
    }

    public Task<List<Referral>> GetReceivedAsync(int doctorId, IReadOnlyCollection<int> branchDepartmentIds, string? status, int take)
    {
        var bdIds = branchDepartmentIds.ToList();

        var query = WithDetails().AsNoTracking()
            .Where(r => r.ToDoctorId == doctorId ||
                        (r.ToDoctorId == null && r.ToDoctorBranchDepartment != null &&
                         bdIds.Contains(r.ToDoctorBranchDepartment.BranchDepartmentId)));

        if (!string.IsNullOrEmpty(status)) query = query.Where(r => r.Status == status);

        return query.OrderByDescending(r => r.CreatedAt).Take(take).ToListAsync();
    }

    public Task<List<Referral>> GetSentAsync(int doctorId, string? status, int take)
    {
        var query = WithDetails().AsNoTracking().Where(r => r.FromDoctorId == doctorId);

        if (!string.IsNullOrEmpty(status)) query = query.Where(r => r.Status == status);

        return query.OrderByDescending(r => r.CreatedAt).Take(take).ToListAsync();
    }

    public Task<List<Referral>> SearchAsync(IReadOnlyCollection<int>? branchIds, string? status, string? text, int take)
    {
        var query = WithDetails().AsNoTracking();

        if (branchIds is not null)
        {
            var ids = branchIds.ToList();
            query = query.Where(r =>
                (r.FromDoctorBranchDepartment != null && ids.Contains(r.FromDoctorBranchDepartment.BranchDepartment!.BranchId)) ||
                (r.ToDoctorBranchDepartment != null && ids.Contains(r.ToDoctorBranchDepartment.BranchDepartment!.BranchId)));
        }

        if (!string.IsNullOrEmpty(status)) query = query.Where(r => r.Status == status);

        if (!string.IsNullOrWhiteSpace(text))
        {
            var term = text.Trim();
            query = query.Where(r =>
                r.ReferralNo.Contains(term) ||
                r.Patient.FullName.Contains(term) ||
                r.Patient.PatientNo.Contains(term) ||
                r.Patient.Phone.Contains(term) ||
                r.FromDoctor.FullName.Contains(term) ||
                (r.ToDoctor != null && r.ToDoctor.FullName.Contains(term)));
        }

        return query.OrderByDescending(r => r.CreatedAt).Take(take).ToListAsync();
    }

    public Task<List<Referral>> GetForPatientAsync(int patientId)
    {
        return WithDetails().AsNoTracking()
            .Where(r => r.PatientId == patientId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    public Task<List<Referral>> GetForConsultationAsync(long consultationId)
    {
        return WithDetails().AsNoTracking()
            .Where(r => r.ConsultationId == consultationId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    public Task<bool> HasOpenDuplicateAsync(long consultationId, int toBranchDepartmentId, int? toDoctorId)
    {
        return _context.Referrals.AsNoTracking().AnyAsync(r =>
            r.ConsultationId == consultationId &&
            (r.Status == ReferralStatus.Pending || r.Status == ReferralStatus.Accepted) &&
            r.ToDoctorBranchDepartment != null &&
            r.ToDoctorBranchDepartment.BranchDepartmentId == toBranchDepartmentId &&
            r.ToDoctorId == toDoctorId);
    }

    public Task<List<Referral>> GetOverdueAsync(DateTime now, int take)
    {
        return _context.Referrals
            .Where(r => (r.Status == ReferralStatus.Pending || r.Status == ReferralStatus.Accepted) &&
                        r.AccessExpiresAt != null && r.AccessExpiresAt < now)
            .OrderBy(r => r.AccessExpiresAt)
            .Take(take)
            .ToListAsync();
    }

    public Task<int> CountPendingReceivedAsync(int doctorId, IReadOnlyCollection<int> branchDepartmentIds)
    {
        var bdIds = branchDepartmentIds.ToList();
        var now = DateTime.Now;

        return _context.Referrals.AsNoTracking().CountAsync(r =>
            r.Status == ReferralStatus.Pending &&
            (r.AccessExpiresAt == null || r.AccessExpiresAt >= now) &&
            (r.ToDoctorId == doctorId ||
             (r.ToDoctorId == null && r.ToDoctorBranchDepartment != null &&
              bdIds.Contains(r.ToDoctorBranchDepartment.BranchDepartmentId))));
    }

    // ------------------------------------------------------------------ lookups

    public Task<Doctor?> GetDoctorByUserIdAsync(string userId)
    {
        var today = DateTime.Today;

        return _context.Doctors.AsNoTracking()
            .Include(d => d.DoctorBranchDepartments
                .Where(a => a.IsActive && (a.EndDate == null || a.EndDate >= today)))
            .FirstOrDefaultAsync(d => d.UserId == userId);
    }

    public Task<List<DoctorBranchDepartment>> GetActiveAssignmentsAsync()
    {
        var today = DateTime.Today;

        return _context.DoctorBranchDepartments.AsNoTracking()
            .Include(a => a.Doctor)
            .Include(a => a.BranchDepartment!).ThenInclude(bd => bd.Branch)
            .Include(a => a.BranchDepartment!).ThenInclude(bd => bd.Department)
            .Where(a => a.IsActive
                        && (a.EndDate == null || a.EndDate >= today)
                        && a.Doctor!.IsActive
                        && a.BranchDepartment!.IsActive
                        && a.BranchDepartment.Branch!.IsActive
                        && a.BranchDepartment.Department!.IsActive)
            .OrderBy(a => a.BranchDepartment!.Branch!.BranchName)
            .ThenBy(a => a.BranchDepartment!.Department!.DepartmentName)
            .ThenBy(a => a.Doctor!.FullName)
            .ToListAsync();
    }

    public Task<DoctorBranchDepartment?> GetAssignmentAsync(int doctorBranchDepartmentId)
    {
        return _context.DoctorBranchDepartments.AsNoTracking()
            .Include(a => a.Doctor)
            .Include(a => a.BranchDepartment!).ThenInclude(bd => bd.Branch)
            .Include(a => a.BranchDepartment!).ThenInclude(bd => bd.Department)
            .FirstOrDefaultAsync(a => a.DoctorBranchDepartmentId == doctorBranchDepartmentId);
    }

    public Task<Consultation?> GetConsultationAsync(long consultationId)
    {
        return _context.Consultations.AsNoTracking()
            .Include(c => c.Patient)
            .Include(c => c.Doctor)
            .Include(c => c.Appointment).ThenInclude(a => a.ScheduleSlot)
            .FirstOrDefaultAsync(c => c.ConsultationId == consultationId);
    }

    public Task<List<int>> GetActiveBranchIdsAsync(string userId)
    {
        return _context.UserBranches.AsNoTracking()
            .Where(ub => ub.UserId == userId && ub.IsActive)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync();
    }

    public Task<bool> HasConsultationWithPatientAsync(int doctorId, int patientId)
    {
        return _context.Consultations.AsNoTracking().AnyAsync(c => c.DoctorId == doctorId && c.PatientId == patientId);
    }

    public Task<bool> HasOpenReferralAccessAsync(int doctorId, IReadOnlyCollection<int> branchDepartmentIds, int patientId, DateTime now)
    {
        var bdIds = branchDepartmentIds.ToList();

        return _context.Referrals.AsNoTracking().AnyAsync(r =>
            r.PatientId == patientId &&
            (r.Status == ReferralStatus.Pending || r.Status == ReferralStatus.Accepted) &&
            r.AccessExpiresAt != null && r.AccessExpiresAt >= now &&
            (r.ToDoctorId == doctorId ||
             (r.ToDoctorId == null && r.ToDoctorBranchDepartment != null &&
              bdIds.Contains(r.ToDoctorBranchDepartment.BranchDepartmentId))));
    }

    public Task<List<AuditLog>> GetAuditsAsync(long referralId, int take)
    {
        var id = referralId.ToString();

        return _context.Set<AuditLog>().AsNoTracking()
            .Where(a => a.EntityName == nameof(Referral) && a.EntityId == id)
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .ToListAsync();
    }

    public async Task<Dictionary<string, string>> GetUserNamesAsync(IReadOnlyCollection<string> userIds)
    {
        var ids = userIds.Distinct().ToList();

        if (ids.Count == 0) return new Dictionary<string, string>();

        return await _context.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => string.IsNullOrWhiteSpace(u.FullName) ? (u.Email ?? u.Id) : u.FullName);
    }

    public void Add(Referral entity) => _context.Referrals.Add(entity);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
