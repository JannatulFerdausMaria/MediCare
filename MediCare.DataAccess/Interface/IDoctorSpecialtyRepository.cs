using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IDoctorSpecialtyRepository
{
    Task<DoctorSpecialty?> GetByIdAsync(int doctorId, int specialtyId);
    Task<IEnumerable<DoctorSpecialty>> GetAllAsync();
    Task AddAsync(DoctorSpecialty entity);
    Task UpdateAsync(DoctorSpecialty entity);
    Task DeleteAsync(int doctorId, int specialtyId);
}
