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
}
