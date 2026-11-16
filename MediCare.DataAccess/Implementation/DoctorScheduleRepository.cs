using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;

namespace MediCare.DataAccess.Implementation;

public class DoctorScheduleRepository : IDoctorScheduleRepository
{
    private readonly ApplicationDbContext _context;

    public DoctorScheduleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DoctorSchedule?> GetByIdAsync(int doctorScheduleId)
    {
        return await _context.Set<DoctorSchedule>().FindAsync(doctorScheduleId);
    }

    public async Task<IEnumerable<DoctorSchedule>> GetAllAsync()
    {
        return await _context.Set<DoctorSchedule>().ToListAsync();
    }

    public async Task AddAsync(DoctorSchedule entity)
    {
        await _context.Set<DoctorSchedule>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(DoctorSchedule entity)
    {
        _context.Set<DoctorSchedule>().Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int doctorScheduleId)
    {
        var entity = await _context.Set<DoctorSchedule>().FindAsync(doctorScheduleId);

        if (entity is not null)
        {
            _context.Set<DoctorSchedule>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
