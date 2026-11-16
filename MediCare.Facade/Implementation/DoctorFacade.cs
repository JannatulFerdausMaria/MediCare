using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class DoctorFacade : IDoctorFacade
{
    private readonly IDoctorRepository _repository;

    public DoctorFacade(IDoctorRepository repository)
    {
        _repository = repository;
    }

    public Task<Doctor?> GetByIdAsync(int doctorId)
    {
        return _repository.GetByIdAsync(doctorId);
    }

    public Task<IEnumerable<Doctor>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Doctor entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Doctor entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int doctorId)
    {
        return _repository.DeleteAsync(doctorId);
    }
}
