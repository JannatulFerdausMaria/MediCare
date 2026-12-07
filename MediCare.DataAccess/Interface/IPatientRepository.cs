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

    // Active patients whose name, phone, Patient No or email contains the text (searched in the database).
    Task<List<Patient>> SearchAsync(string text, int take);

    // Active patients with exactly this phone number (duplicate check for walk-in registration).
    Task<List<Patient>> GetByPhoneAsync(string phone);
}
