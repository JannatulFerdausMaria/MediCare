using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class DepartmentSpecialtyFacade : IDepartmentSpecialtyFacade
{
    private readonly IDepartmentSpecialtyRepository _repository;

    public DepartmentSpecialtyFacade(IDepartmentSpecialtyRepository repository)
    {
        _repository = repository;
    }

    public Task<DepartmentSpecialty?> GetByIdAsync(int departmentId, int specialtyId)
    {
        return _repository.GetByIdAsync(departmentId, specialtyId);
    }

    public Task<IEnumerable<DepartmentSpecialty>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(DepartmentSpecialty entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(DepartmentSpecialty entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int departmentId, int specialtyId)
    {
        return _repository.DeleteAsync(departmentId, specialtyId);
    }
}
