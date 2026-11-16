namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IDoctorFacade
{
    Task<Doctor?> GetByIdAsync(int doctorId);
    Task<IEnumerable<Doctor>> GetAllAsync();
    Task AddAsync(Doctor entity);
    Task UpdateAsync(Doctor entity);
    Task DeleteAsync(int doctorId);
}
