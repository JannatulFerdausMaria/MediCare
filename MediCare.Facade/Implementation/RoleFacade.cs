using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class RoleFacade : IRoleFacade
{
    private readonly IRoleRepository _repository;

    public RoleFacade(IRoleRepository repository)
    {
        _repository = repository;
    }

    public Task<Role?> GetByIdAsync(string id)
    {
        return _repository.GetByIdAsync(id);
    }

    public Task<IEnumerable<Role>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Role entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Role entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(string id)
    {
        return _repository.DeleteAsync(id);
    }
}
