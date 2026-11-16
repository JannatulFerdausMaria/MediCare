using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IBranchWorkingHourRepository
{
    Task<BranchWorkingHour?> GetByIdAsync(int branchWorkingHourId);
    Task<IEnumerable<BranchWorkingHour>> GetAllAsync();
    Task AddAsync(BranchWorkingHour entity);
    Task UpdateAsync(BranchWorkingHour entity);
    Task DeleteAsync(int branchWorkingHourId);
}
