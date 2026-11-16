using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class UserBranchFacade : IUserBranchFacade
{
    private readonly IUserBranchRepository _repository;

    public UserBranchFacade(IUserBranchRepository repository)
    {
        _repository = repository;
    }

    public Task<UserBranch?> GetByIdAsync(int userBranchId)
    {
        return _repository.GetByIdAsync(userBranchId);
    }

    public Task<IEnumerable<UserBranch>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(UserBranch entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(UserBranch entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int userBranchId)
    {
        return _repository.DeleteAsync(userBranchId);
    }
}
