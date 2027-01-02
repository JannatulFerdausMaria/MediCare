using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class AppointmentRepository : IAppointmentRepository
{
    // Same values as MediCare.Framework.AppointmentStatus.
    // (DataAccess does not need the whole Framework class for two strings.)
    private const string Pending = "Pending";
    private const string Confirmed = "Confirmed";

    private readonly ApplicationDbContext _context;

    public AppointmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Appointment?> GetByIdAsync(long appointmentId)
    {
        return await _context.Set<Appointment>().FindAsync(appointmentId);
    }

    public async Task<IEnumerable<Appointment>> GetAllAsync()
    {
        return await _context.Set<Appointment>().ToListAsync();
    }

    public async Task AddAsync(Appointment entity)
    {
        await _context.Set<Appointment>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Appointment entity)
    {
        _context.Set<Appointment>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long appointmentId)
    {
        var entity = await _context.Set<Appointment>().FindAsync(appointmentId);

        if (entity is not null)
        {
            _context.Set<Appointment>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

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

    public async Task<ScheduleSlot?> LockSlotAsync(long scheduleSlotId)
    {
        // UPDLOCK + HOLDLOCK: only one transaction at a time can hold this slot row.
        var rows = await _context.Set<ScheduleSlot>()
            .FromSqlInterpolated(
                $"SELECT * FROM ScheduleSlot WITH (UPDLOCK, HOLDLOCK) WHERE ScheduleSlotId = {scheduleSlotId}")
            .AsNoTracking()
            .ToListAsync();

        return rows.FirstOrDefault();
    }

    // Active = Confirmed, or Pending whose hold time is not over yet.
    private IQueryable<Appointment> Reserved(DateTime now)
    {
        return _context.Set<Appointment>()
            .Where(a => a.IsSlotReserved &&
                        (a.Status == Confirmed ||
                         (a.Status == Pending && (a.ExpiresAt == null || a.ExpiresAt > now))));
    }

    public async Task<int> CountReservedAsync(long scheduleSlotId, DateTime now)
    {
        return await Reserved(now).CountAsync(a => a.ScheduleSlotId == scheduleSlotId);
    }

    public async Task<Dictionary<long, int>> CountReservedAsync(IEnumerable<long> scheduleSlotIds, DateTime now)
    {
        var ids = scheduleSlotIds.Distinct().ToList();

        if (ids.Count == 0)
        {
            return new Dictionary<long, int>();
        }

        return await Reserved(now)
            .Where(a => ids.Contains(a.ScheduleSlotId))
            .GroupBy(a => a.ScheduleSlotId)
            .Select(g => new { SlotId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SlotId, x => x.Count);
    }

    public async Task<bool> PatientHasClashAsync(int patientId, DateTime date, TimeSpan start, TimeSpan end,
                                                 long? exceptAppointmentId, DateTime now)
    {
        var day = date.Date;

        return await Reserved(now)
            .Where(a => a.PatientId == patientId &&
                        (!exceptAppointmentId.HasValue || a.AppointmentId != exceptAppointmentId.Value))
            .AnyAsync(a => a.ScheduleSlot.SlotDate == day &&
                           a.ScheduleSlot.StartTime < end &&
                           start < a.ScheduleSlot.EndTime);
    }

    public async Task<Appointment?> GetForUpdateAsync(long appointmentId)
    {
        // No Include: only the appointment row is tracked and updated.
        return await _context.Set<Appointment>().FindAsync(appointmentId);
    }

    // Base query for read-only screens.
    private IQueryable<Appointment> QueryWithDetails()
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

    public async Task<Appointment?> GetDetailsAsync(long appointmentId)
    {
        return await QueryWithDetails()
            .Include(a => a.BookedByUser)
            .Include(a => a.AppointmentStatusHistories)
                .ThenInclude(h => h.ChangedByUser)
            .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);
    }

    public async Task<List<Appointment>> SearchAsync(int? patientId, DateTime? date, string? status,
                                                     int? doctorBranchDepartmentId)
    {
        var query = QueryWithDetails();

        if (patientId.HasValue)
        {
            query = query.Where(a => a.PatientId == patientId.Value);
        }

        if (date.HasValue)
        {
            var day = date.Value.Date;
            query = query.Where(a => a.ScheduleSlot.SlotDate == day);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(a => a.Status == status);
        }

        if (doctorBranchDepartmentId.HasValue)
        {
            query = query.Where(a => a.ScheduleSlot.DoctorBranchDepartmentId == doctorBranchDepartmentId.Value);
        }

        return await query
            .OrderByDescending(a => a.ScheduleSlot.SlotDate)
            .ThenBy(a => a.ScheduleSlot.StartTime)
            .Take(500)
            .ToListAsync();
    }

    public async Task<List<Appointment>> GetOverdueHoldsAsync(DateTime now)
    {
        return await _context.Set<Appointment>()
            .Where(a => a.Status == Pending && a.ExpiresAt != null && a.ExpiresAt <= now)
            .ToListAsync();
    }

    public Task<int> CountHistoryAsync(long appointmentId, string reasonStart)
    {
        return _context.Set<AppointmentStatusHistory>()
            .CountAsync(h => h.AppointmentId == appointmentId && h.Reason != null && h.Reason.StartsWith(reasonStart));
    }

    public Task<int> CountNoShowsAsync(int patientId, DateTime since, string waivedReasonStart)
    {
        var day = since.Date;

        return _context.Set<Appointment>()
            .CountAsync(a => a.PatientId == patientId && a.Status == "NoShow" && a.ScheduleSlot.SlotDate >= day &&
                             !a.AppointmentStatusHistories.Any(h => h.Reason != null && h.Reason.StartsWith(waivedReasonStart)));
    }

    public Task<bool> HadCompletedVisitAsync(int patientId, int doctorId, DateTime fromDate, DateTime toDate)
    {
        var from = fromDate.Date;
        var to = toDate.Date;

        return _context.Set<Appointment>()
            .AnyAsync(a => a.PatientId == patientId && a.Status == "Completed" &&
                           a.ScheduleSlot.DoctorBranchDepartment.DoctorId == doctorId &&
                           a.ScheduleSlot.SlotDate >= from && a.ScheduleSlot.SlotDate <= to);
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }
}
