using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class PatientFacade : IPatientFacade
{
    private readonly IPatientRepository _repository;

    public PatientFacade(IPatientRepository repository)
    {
        _repository = repository;
    }

    public Task<Patient?> GetByIdAsync(int patientId)
    {
        return _repository.GetByIdAsync(patientId);
    }

    public Task<IEnumerable<Patient>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Patient entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Patient entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int patientId)
    {
        return _repository.DeleteAsync(patientId);
    }

    public Task<List<Patient>> SearchAsync(string text)
    {
        return _repository.SearchAsync(text, 20);
    }

    public Task<List<Patient>> GetByPhoneAsync(string phone)
    {
        return _repository.GetByPhoneAsync(phone);
    }

    public async Task<Patient> RegisterWalkInAsync(string fullName, string phone, string gender, DateTime? dateOfBirth,
                                                   string? address, string? city)
    {
        var patient = new Patient
        {
            // Same format as online registration (AccountController.Register).
            PatientNo = "PAT" + Guid.NewGuid().ToString("N")[..12].ToUpper(),
            UserId = null, // walk-in: no login account
            FullName = fullName.Trim(),
            Phone = phone.Trim(),
            Gender = gender,
            DateOfBirth = dateOfBirth,
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
            City = string.IsNullOrWhiteSpace(city) ? null : city.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(patient);
        return patient;
    }
}
