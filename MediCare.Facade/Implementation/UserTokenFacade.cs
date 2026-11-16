using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class UserTokenFacade : IUserTokenFacade
{
    private readonly IUserTokenRepository _repository;

    public UserTokenFacade(IUserTokenRepository repository)
    {
        _repository = repository;
    }

    public Task<UserToken?> GetByIdAsync(string userId, string loginProvider, string name)
    {
        return _repository.GetByIdAsync(userId, loginProvider, name);
    }

    public Task<IEnumerable<UserToken>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(UserToken entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(UserToken entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(string userId, string loginProvider, string name)
    {
        return _repository.DeleteAsync(userId, loginProvider, name);
    }
}
