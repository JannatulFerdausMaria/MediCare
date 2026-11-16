using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class DepartmentFacade : IDepartmentFacade
{
    private readonly IDepartmentRepository _repository;

    public DepartmentFacade(IDepartmentRepository repository)
    {
        _repository = repository;
    }

    public Task<Department?> GetByIdAsync(int departmentId)
    {
        return _repository.GetByIdAsync(departmentId);
    }

    public Task<IEnumerable<Department>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Department entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Department entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int departmentId)
    {
        return _repository.DeleteAsync(departmentId);
    }
}
