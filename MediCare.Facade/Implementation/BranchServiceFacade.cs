using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class BranchServiceFacade : IBranchServiceFacade
{
    private readonly IBranchServiceRepository _repository;

    public BranchServiceFacade(IBranchServiceRepository repository)
    {
        _repository = repository;
    }

    public Task<BranchService?> GetByIdAsync(int branchServiceId)
    {
        return _repository.GetByIdAsync(branchServiceId);
    }

    public Task<IEnumerable<BranchService>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(BranchService entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(BranchService entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int branchServiceId)
    {
        return _repository.DeleteAsync(branchServiceId);
    }
}
