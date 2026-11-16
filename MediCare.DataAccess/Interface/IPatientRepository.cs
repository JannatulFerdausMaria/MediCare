using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(int patientId);
    Task<IEnumerable<Patient>> GetAllAsync();
    Task AddAsync(Patient entity);
    Task UpdateAsync(Patient entity);
    Task DeleteAsync(int patientId);
}
