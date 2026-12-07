namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IPatientFacade
{
    Task<Patient?> GetByIdAsync(int patientId);
    Task<IEnumerable<Patient>> GetAllAsync();
    Task AddAsync(Patient entity);
    Task UpdateAsync(Patient entity);
    Task DeleteAsync(int patientId);

    // Reception: find a patient by name, phone, Patient No or email.
    Task<List<Patient>> SearchAsync(string text);

    // Reception: patients that already use this phone number (to avoid duplicates).
    Task<List<Patient>> GetByPhoneAsync(string phone);

    // Reception: register a walk-in patient (no login account). Returns the saved patient.
    Task<Patient> RegisterWalkInAsync(string fullName, string phone, string gender, DateTime? dateOfBirth,
                                      string? address, string? city);
}
