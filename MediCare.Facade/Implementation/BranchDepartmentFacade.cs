using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class BranchDepartmentFacade : IBranchDepartmentFacade
{
    private readonly IBranchDepartmentRepository _repository;

    public BranchDepartmentFacade(IBranchDepartmentRepository repository)
    {
        _repository = repository;
    }

    public Task<BranchDepartment?> GetByIdAsync(int branchDepartmentId)
    {
        return _repository.GetByIdAsync(branchDepartmentId);
    }

    public Task<IEnumerable<BranchDepartment>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(BranchDepartment entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(BranchDepartment entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int branchDepartmentId)
    {
        return _repository.DeleteAsync(branchDepartmentId);
    }
}
