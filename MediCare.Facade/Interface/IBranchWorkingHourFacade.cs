namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IBranchWorkingHourFacade
{
    Task<BranchWorkingHour?> GetByIdAsync(int branchWorkingHourId);
    Task<IEnumerable<BranchWorkingHour>> GetAllAsync();
    Task AddAsync(BranchWorkingHour entity);
    Task UpdateAsync(BranchWorkingHour entity);
    Task DeleteAsync(int branchWorkingHourId);
}
