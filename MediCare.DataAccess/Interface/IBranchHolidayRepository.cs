using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IBranchHolidayRepository
{
    Task<BranchHoliday?> GetByIdAsync(int branchHolidayId);
    Task<IEnumerable<BranchHoliday>> GetAllAsync();
    Task AddAsync(BranchHoliday entity);
    Task UpdateAsync(BranchHoliday entity);
    Task DeleteAsync(int branchHolidayId);
}
