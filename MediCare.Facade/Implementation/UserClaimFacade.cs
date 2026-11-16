using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class UserClaimFacade : IUserClaimFacade
{
    private readonly IUserClaimRepository _repository;

    public UserClaimFacade(IUserClaimRepository repository)
    {
        _repository = repository;
    }

    public Task<UserClaim?> GetByIdAsync(int id)
    {
        return _repository.GetByIdAsync(id);
    }

    public Task<IEnumerable<UserClaim>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(UserClaim entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(UserClaim entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int id)
    {
        return _repository.DeleteAsync(id);
    }
}
