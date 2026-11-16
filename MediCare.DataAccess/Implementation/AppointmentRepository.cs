using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class AppointmentRepository : IAppointmentRepository
{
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
}
