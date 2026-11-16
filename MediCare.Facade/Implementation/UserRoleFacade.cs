using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class UserRoleFacade : IUserRoleFacade
{
    private readonly IUserRoleRepository _repository;

    public UserRoleFacade(IUserRoleRepository repository)
    {
        _repository = repository;
    }

    public Task<UserRole?> GetByIdAsync(string userId, string roleId)
    {
        return _repository.GetByIdAsync(userId, roleId);
    }

    public Task<IEnumerable<UserRole>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(UserRole entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(UserRole entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(string userId, string roleId)
    {
        return _repository.DeleteAsync(userId, roleId);
    }
}
