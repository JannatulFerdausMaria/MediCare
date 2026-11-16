using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class AppointmentStatusHistoryRepository : IAppointmentStatusHistoryRepository
{
    private readonly ApplicationDbContext _context;

    public AppointmentStatusHistoryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AppointmentStatusHistory?> GetByIdAsync(long appointmentStatusHistoryId)
    {
        return await _context.Set<AppointmentStatusHistory>().FindAsync(appointmentStatusHistoryId);
    }

    public async Task<IEnumerable<AppointmentStatusHistory>> GetAllAsync()
    {
        return await _context.Set<AppointmentStatusHistory>().ToListAsync();
    }

    public async Task AddAsync(AppointmentStatusHistory entity)
    {
        await _context.Set<AppointmentStatusHistory>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AppointmentStatusHistory entity)
    {
        _context.Set<AppointmentStatusHistory>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(long appointmentStatusHistoryId)
    {
        var entity = await _context.Set<AppointmentStatusHistory>().FindAsync(appointmentStatusHistoryId);

        if (entity is not null)
        {
            _context.Set<AppointmentStatusHistory>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
