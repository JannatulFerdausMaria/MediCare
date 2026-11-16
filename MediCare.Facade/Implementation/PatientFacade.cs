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
}
