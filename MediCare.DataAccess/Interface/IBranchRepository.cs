using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IBranchRepository
{
    Task<Branch?> GetByIdAsync(int branchId);
    Task<IEnumerable<Branch>> GetAllAsync();
    Task AddAsync(Branch entity);
    Task UpdateAsync(Branch entity);
    Task DeleteAsync(int branchId);
}
