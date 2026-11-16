namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IBranchDepartmentFacade
{
    Task<BranchDepartment?> GetByIdAsync(int branchDepartmentId);
    Task<IEnumerable<BranchDepartment>> GetAllAsync();
    Task AddAsync(BranchDepartment entity);
    Task UpdateAsync(BranchDepartment entity);
    Task DeleteAsync(int branchDepartmentId);
}
