using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class QueueTokenRepository : IQueueTokenRepository
{
    // Same value as MediCare.Framework.QueueStatus.Cancelled.
    private const string Cancelled = "Cancelled";

    private readonly ApplicationDbContext _context;

    public QueueTokenRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<QueueToken?> GetByIdAsync(long queueTokenId)
    {
        return await _context.Set<QueueToken>().FindAsync(queueTokenId);
    }

    public async Task<IEnumerable<QueueToken>> GetAllAsync()
    {
        return await _context.Set<QueueToken>().ToListAsync();
    }

    public async Task AddAsync(QueueToken entity)
    {
        await _context.Set<QueueToken>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(QueueToken entity)
    {
        _context.Set<QueueToken>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long queueTokenId)
    {
        var entity = await _context.Set<QueueToken>().FindAsync(queueTokenId);

        if (entity is not null)
        {
            _context.Set<QueueToken>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---------------- Queue engine helpers ----------------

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

    public async Task<List<QueueToken>> LockQueueAsync(int doctorBranchDepartmentId, DateTime tokenDate)
    {
        var day = tokenDate.Date;

        // HOLDLOCK also locks the empty "gap" after the last token,
        // so nobody else can insert a token for this doctor/day until we commit.
        return await _context.Set<QueueToken>()
            .FromSqlInterpolated(
                $"SELECT * FROM QueueToken WITH (UPDLOCK, HOLDLOCK) WHERE DoctorBranchDepartmentId = {doctorBranchDepartmentId} AND TokenDate = {day}")
            .ToListAsync();
    }

    public async Task<QueueToken?> GetReadOnlyAsync(long queueTokenId)
    {
        return await _context.Set<QueueToken>()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.QueueTokenId == queueTokenId);
    }

    public async Task<QueueToken?> GetDetailsAsync(long queueTokenId)
    {
        return await _context.Set<QueueToken>()
            .AsNoTracking()
            .Include(t => t.Patient)
            .Include(t => t.Appointment)
                .ThenInclude(a => a!.ScheduleSlot)
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.Doctor)
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.BranchDepartment!)
                    .ThenInclude(bd => bd.Branch)
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.BranchDepartment!)
                    .ThenInclude(bd => bd.Department)
            .FirstOrDefaultAsync(t => t.QueueTokenId == queueTokenId);
    }

    public void Add(QueueToken token)
    {
        _context.Set<QueueToken>().Add(token);
    }

    public async Task<QueueToken?> GetActiveForAppointmentAsync(long appointmentId)
    {
        return await _context.Set<QueueToken>()
            .AsNoTracking()
            .Where(t => t.AppointmentId == appointmentId && t.Status != Cancelled)
            .OrderByDescending(t => t.QueueTokenId)
            .FirstOrDefaultAsync();
    }

    public async Task<Dictionary<long, QueueToken>> GetActiveForAppointmentsAsync(IEnumerable<long> appointmentIds)
    {
        var ids = appointmentIds.Distinct().ToList();

        if (ids.Count == 0)
        {
            return new Dictionary<long, QueueToken>();
        }

        var tokens = await _context.Set<QueueToken>()
            .AsNoTracking()
            .Where(t => t.AppointmentId != null && ids.Contains(t.AppointmentId.Value) && t.Status != Cancelled)
            .ToListAsync();

        return tokens
            .GroupBy(t => t.AppointmentId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.QueueTokenId).First());
    }

    public async Task<List<QueueToken>> GetQueueAsync(int doctorBranchDepartmentId, DateTime tokenDate)
    {
        var day = tokenDate.Date;

        return await _context.Set<QueueToken>()
            .AsNoTracking()
            .Include(t => t.Patient)
            .Include(t => t.Appointment)
                .ThenInclude(a => a!.ScheduleSlot)
            .Where(t => t.DoctorBranchDepartmentId == doctorBranchDepartmentId && t.TokenDate == day)
            .OrderBy(t => t.TokenNumber)
            .ToListAsync();
    }

    public async Task<List<QueueToken>> GetDayAsync(DateTime tokenDate, int? branchId)
    {
        var day = tokenDate.Date;

        var query = _context.Set<QueueToken>()
            .AsNoTracking()
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.Doctor)
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.BranchDepartment!)
                    .ThenInclude(bd => bd.Branch)
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.BranchDepartment!)
                    .ThenInclude(bd => bd.Department)
            .Where(t => t.TokenDate == day);

        if (branchId.HasValue)
        {
            query = query.Where(t => t.DoctorBranchDepartment.BranchDepartment!.BranchId == branchId.Value);
        }

        return await query.OrderBy(t => t.TokenNumber).ToListAsync();
    }

    public async Task<List<QueueToken>> GetWalkInsAsync(DateTime tokenDate, int? doctorBranchDepartmentId)
    {
        var day = tokenDate.Date;

        var query = _context.Set<QueueToken>()
            .AsNoTracking()
            .Include(t => t.Patient)
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.Doctor)
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.BranchDepartment!)
                    .ThenInclude(bd => bd.Branch)
            .Include(t => t.DoctorBranchDepartment)
                .ThenInclude(d => d.BranchDepartment!)
                    .ThenInclude(bd => bd.Department)
            .Where(t => t.TokenDate == day && t.AppointmentId == null);

        if (doctorBranchDepartmentId.HasValue)
        {
            query = query.Where(t => t.DoctorBranchDepartmentId == doctorBranchDepartmentId.Value);
        }

        return await query.OrderBy(t => t.CreatedAt).ToListAsync();
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }
}
