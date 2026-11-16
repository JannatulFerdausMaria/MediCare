namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IDoctorSpecialtyFacade
{
    Task<DoctorSpecialty?> GetByIdAsync(int doctorId, int specialtyId);
    Task<IEnumerable<DoctorSpecialty>> GetAllAsync();
    Task AddAsync(DoctorSpecialty entity);
    Task UpdateAsync(DoctorSpecialty entity);
    Task DeleteAsync(int doctorId, int specialtyId);
}
