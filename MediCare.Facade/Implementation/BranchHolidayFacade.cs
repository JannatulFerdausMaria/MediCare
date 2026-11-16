using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class BranchHolidayFacade : IBranchHolidayFacade
{
    private readonly IBranchHolidayRepository _repository;

    public BranchHolidayFacade(IBranchHolidayRepository repository)
    {
        _repository = repository;
    }

    public Task<BranchHoliday?> GetByIdAsync(int branchHolidayId)
    {
        return _repository.GetByIdAsync(branchHolidayId);
    }

    public Task<IEnumerable<BranchHoliday>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(BranchHoliday entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(BranchHoliday entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int branchHolidayId)
    {
        return _repository.DeleteAsync(branchHolidayId);
    }
}
