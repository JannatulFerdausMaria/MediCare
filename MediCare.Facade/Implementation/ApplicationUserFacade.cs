using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class ApplicationUserFacade : IApplicationUserFacade
{
    private readonly IApplicationUserRepository _repository;

    public ApplicationUserFacade(IApplicationUserRepository repository)
    {
        _repository = repository;
    }

    public Task<ApplicationUser?> GetByIdAsync(string id)
    {
        return _repository.GetByIdAsync(id);
    }

    public Task<IEnumerable<ApplicationUser>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(ApplicationUser entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(ApplicationUser entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(string id)
    {
        return _repository.DeleteAsync(id);
    }
}
