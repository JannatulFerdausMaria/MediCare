using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class FeedbackRepository : IFeedbackRepository
{
    private readonly ApplicationDbContext _context;

    public FeedbackRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Feedback?> GetByIdAsync(long feedbackId)
    {
        return await _context.Set<Feedback>().FindAsync(feedbackId);
    }

    public async Task<IEnumerable<Feedback>> GetAllAsync()
    {
        return await _context.Set<Feedback>().ToListAsync();
    }

    public async Task AddAsync(Feedback entity)
    {
        await _context.Set<Feedback>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Feedback entity)
    {
        _context.Set<Feedback>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long feedbackId)
    {
        var entity = await _context.Set<Feedback>().FindAsync(feedbackId);

        if (entity is not null)
        {
            _context.Set<Feedback>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    // ---- Patient feedback (Task 13, FR-60) ----

    private IQueryable<Appointment> AppointmentsWithDetails() => _context.Appointments
        .AsNoTracking()
        .Include(a => a.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment).ThenInclude(d => d!.Doctor)
        .Include(a => a.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment).ThenInclude(d => d!.BranchDepartment).ThenInclude(b => b!.Branch)
        .Include(a => a.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment).ThenInclude(d => d!.BranchDepartment).ThenInclude(b => b!.Department)
        .AsSplitQuery();

    public Task<List<Appointment>> GetCompletedAppointmentsAsync(int patientId, DateTime since)
    {
        var sinceDate = since.Date;

        return AppointmentsWithDetails()
            .Where(a => a.PatientId == patientId &&
                        a.Status == AppointmentStatus.Completed &&
                        a.ScheduleSlot.SlotDate >= sinceDate)
            .OrderByDescending(a => a.ScheduleSlot.SlotDate).ThenByDescending(a => a.ScheduleSlot.StartTime)
            .ToListAsync();
    }

    public Task<Appointment?> GetPatientAppointmentAsync(int patientId, long appointmentId)
    {
        return AppointmentsWithDetails()
            .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId && a.PatientId == patientId);
    }

    public Task<List<Feedback>> GetByPatientAsync(int patientId)
    {
        return _context.Feedbacks
            .AsNoTracking()
            .Include(f => f.Appointment).ThenInclude(a => a!.ScheduleSlot).ThenInclude(s => s.DoctorBranchDepartment).ThenInclude(d => d!.Doctor)
            .Where(f => f.PatientId == patientId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();
    }

    public Task<bool> ExistsForAppointmentAsync(long appointmentId)
    {
        return _context.Feedbacks.AnyAsync(f => f.AppointmentId == appointmentId);
    }

    public void Add(Feedback feedback) => _context.Feedbacks.Add(feedback);

    public void Add(AuditLog auditLog) => _context.AuditLogs.Add(auditLog);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
