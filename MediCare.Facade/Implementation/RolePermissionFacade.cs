using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class RolePermissionFacade : IRolePermissionFacade
{
    private readonly IRolePermissionRepository _repository;

    public RolePermissionFacade(IRolePermissionRepository repository)
    {
        _repository = repository;
    }

    public Task<RolePermission?> GetByIdAsync(int rolePermissionId)
    {
        return _repository.GetByIdAsync(rolePermissionId);
    }

    public Task<IEnumerable<RolePermission>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(RolePermission entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(RolePermission entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int rolePermissionId)
    {
        return _repository.DeleteAsync(rolePermissionId);
    }
}
