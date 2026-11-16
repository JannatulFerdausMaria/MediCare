using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class DoctorSpecialtyFacade : IDoctorSpecialtyFacade
{
    private readonly IDoctorSpecialtyRepository _repository;

    public DoctorSpecialtyFacade(IDoctorSpecialtyRepository repository)
    {
        _repository = repository;
    }

    public Task<DoctorSpecialty?> GetByIdAsync(int doctorId, int specialtyId)
    {
        return _repository.GetByIdAsync(doctorId, specialtyId);
    }

    public Task<IEnumerable<DoctorSpecialty>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(DoctorSpecialty entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(DoctorSpecialty entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int doctorId, int specialtyId)
    {
        return _repository.DeleteAsync(doctorId, specialtyId);
    }
}
