using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class UserLoginFacade : IUserLoginFacade
{
    private readonly IUserLoginRepository _repository;

    public UserLoginFacade(IUserLoginRepository repository)
    {
        _repository = repository;
    }

    public Task<UserLogin?> GetByIdAsync(string loginProvider, string providerKey)
    {
        return _repository.GetByIdAsync(loginProvider, providerKey);
    }

    public Task<IEnumerable<UserLogin>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(UserLogin entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(UserLogin entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(string loginProvider, string providerKey)
    {
        return _repository.DeleteAsync(loginProvider, providerKey);
    }
}
