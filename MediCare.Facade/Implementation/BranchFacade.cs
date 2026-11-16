using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class BranchFacade : IBranchFacade
{
    private readonly IBranchRepository _repository;

    public BranchFacade(IBranchRepository repository)
    {
        _repository = repository;
    }

    public Task<Branch?> GetByIdAsync(int branchId)
    {
        return _repository.GetByIdAsync(branchId);
    }

    public Task<IEnumerable<Branch>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Branch entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Branch entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int branchId)
    {
        return _repository.DeleteAsync(branchId);
    }
}
