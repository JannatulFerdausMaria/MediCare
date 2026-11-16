using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class PermissionFacade : IPermissionFacade
{
    private readonly IPermissionRepository _repository;

    public PermissionFacade(IPermissionRepository repository)
    {
        _repository = repository;
    }

    public Task<Permission?> GetByIdAsync(int permissionId)
    {
        return _repository.GetByIdAsync(permissionId);
    }

    public Task<IEnumerable<Permission>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Permission entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Permission entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int permissionId)
    {
        return _repository.DeleteAsync(permissionId);
    }
}
