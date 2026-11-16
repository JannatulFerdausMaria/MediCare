using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IBranchDepartmentRepository
{
    Task<BranchDepartment?> GetByIdAsync(int branchDepartmentId);
    Task<IEnumerable<BranchDepartment>> GetAllAsync();
    Task AddAsync(BranchDepartment entity);
    Task UpdateAsync(BranchDepartment entity);
    Task DeleteAsync(int branchDepartmentId);
}
