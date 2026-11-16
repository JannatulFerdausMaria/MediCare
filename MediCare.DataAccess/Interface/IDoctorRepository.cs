using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IDoctorRepository
{
    Task<Doctor?> GetByIdAsync(int doctorId);
    Task<IEnumerable<Doctor>> GetAllAsync();
    Task AddAsync(Doctor entity);
    Task UpdateAsync(Doctor entity);
    Task DeleteAsync(int doctorId);
}
