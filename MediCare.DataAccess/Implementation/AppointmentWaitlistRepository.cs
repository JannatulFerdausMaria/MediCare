using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class AppointmentWaitlistRepository : IAppointmentWaitlistRepository
{
    private readonly ApplicationDbContext _context;

    public AppointmentWaitlistRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AppointmentWaitlist?> GetByIdAsync(long appointmentWaitlistId)
    {
        return await _context.Set<AppointmentWaitlist>().FindAsync(appointmentWaitlistId);
    }

    public async Task<IEnumerable<AppointmentWaitlist>> GetAllAsync()
    {
        return await _context.Set<AppointmentWaitlist>().ToListAsync();
    }

    public async Task AddAsync(AppointmentWaitlist entity)
    {
        await _context.Set<AppointmentWaitlist>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AppointmentWaitlist entity)
    {
        _context.Set<AppointmentWaitlist>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long appointmentWaitlistId)
    {
        var entity = await _context.Set<AppointmentWaitlist>().FindAsync(appointmentWaitlistId);

        if (entity is not null)
        {
            _context.Set<AppointmentWaitlist>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---- Waitlist module (Task 26) ----

    public async Task<List<AppointmentWaitlist>> SearchAsync(int? patientId, int? doctorBranchDepartmentId,
                                                             IReadOnlyCollection<string>? statuses)
    {
        var query = _context.Set<AppointmentWaitlist>()
            .AsNoTracking()
            .Include(w => w.Patient)
            .Include(w => w.DoctorBranchDepartment)
                .ThenInclude(d => d.Doctor)
            .Include(w => w.DoctorBranchDepartment)
                .ThenInclude(d => d.BranchDepartment!)
                    .ThenInclude(bd => bd.Branch)
            .Include(w => w.DoctorBranchDepartment)
                .ThenInclude(d => d.BranchDepartment!)
                    .ThenInclude(bd => bd.Department)
            .AsQueryable();

        if (patientId.HasValue)
        {
            query = query.Where(w => w.PatientId == patientId.Value);
        }

        if (doctorBranchDepartmentId.HasValue)
        {
            query = query.Where(w => w.DoctorBranchDepartmentId == doctorBranchDepartmentId.Value);
        }

        if (statuses is not null)
        {
            var list = statuses.ToList();
            query = query.Where(w => list.Contains(w.Status));
        }

        return await query.OrderBy(w => w.CreatedAt).ThenBy(w => w.AppointmentWaitlistId).ToListAsync();
    }

    public async Task<AppointmentWaitlist?> LockAsync(long appointmentWaitlistId)
    {
        // Only one transaction at a time can hold this row (the job and a web request can run together).
        await _context.Set<AppointmentWaitlist>()
            .FromSqlInterpolated(
                $"SELECT * FROM AppointmentWaitlist WITH (UPDLOCK, HOLDLOCK) WHERE AppointmentWaitlistId = {appointmentWaitlistId}")
            .AsNoTracking()
            .ToListAsync();

        var entity = await _context.Set<AppointmentWaitlist>().FindAsync(appointmentWaitlistId);

        if (entity is not null)
        {
            // FindAsync can return an older copy from this request: read the row again.
            await _context.Entry(entity).ReloadAsync();
        }

        return entity;
    }

    public async Task<Appointment?> GetOfferAsync(int patientId, string reasonStart)
    {
        return await _context.Set<Appointment>()
            .AsNoTracking()
            .Include(a => a.ScheduleSlot)
            .Where(a => a.PatientId == patientId &&
                        a.AppointmentStatusHistories.Any(h => h.Reason != null && h.Reason.StartsWith(reasonStart)))
            .OrderByDescending(a => a.AppointmentId)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> HasConfirmedAsync(int patientId, int doctorBranchDepartmentId, DateTime fromDate, DateTime toDate)
    {
        var from = fromDate.Date;
        var to = toDate.Date;

        return await _context.Set<Appointment>()
            .AnyAsync(a => a.PatientId == patientId && a.Status == "Confirmed" &&
                           a.ScheduleSlot.DoctorBranchDepartmentId == doctorBranchDepartmentId &&
                           a.ScheduleSlot.SlotDate >= from && a.ScheduleSlot.SlotDate <= to);
    }

    public async Task<List<string>?> GetAllowedStatusesAsync()
    {
        // Example definition: ([Status]='Cancelled' OR [Status]='Waiting' OR [Status]='Notified')
        var definitions = await _context.Database
            .SqlQueryRaw<string?>(
                "SELECT definition AS [Value] FROM sys.check_constraints " +
                "WHERE parent_object_id = OBJECT_ID('dbo.AppointmentWaitlist')")
            .ToListAsync();

        var definition = definitions.FirstOrDefault(d => d is not null && d.Contains("[Status]", StringComparison.OrdinalIgnoreCase));

        if (definition is null)
        {
            return null;
        }

        var values = Regex.Matches(definition, @"N?'([^']*)'")
            .Select(m => m.Groups[1].Value)
            .Where(v => v.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return values.Count == 0 ? null : values;
    }
}
