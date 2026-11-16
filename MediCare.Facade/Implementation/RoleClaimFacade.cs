using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class RoleClaimFacade : IRoleClaimFacade
{
    private readonly IRoleClaimRepository _repository;

    public RoleClaimFacade(IRoleClaimRepository repository)
    {
        _repository = repository;
    }

    public Task<RoleClaim?> GetByIdAsync(int id)
    {
        return _repository.GetByIdAsync(id);
    }

    public Task<IEnumerable<RoleClaim>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(RoleClaim entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(RoleClaim entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int id)
    {
        return _repository.DeleteAsync(id);
    }
}
