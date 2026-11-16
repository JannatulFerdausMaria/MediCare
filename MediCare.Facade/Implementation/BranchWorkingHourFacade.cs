using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class BranchWorkingHourFacade : IBranchWorkingHourFacade
{
    private readonly IBranchWorkingHourRepository _repository;

    public BranchWorkingHourFacade(IBranchWorkingHourRepository repository)
    {
        _repository = repository;
    }

    public Task<BranchWorkingHour?> GetByIdAsync(int branchWorkingHourId)
    {
        return _repository.GetByIdAsync(branchWorkingHourId);
    }

    public Task<IEnumerable<BranchWorkingHour>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(BranchWorkingHour entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(BranchWorkingHour entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int branchWorkingHourId)
    {
        return _repository.DeleteAsync(branchWorkingHourId);
    }
}
