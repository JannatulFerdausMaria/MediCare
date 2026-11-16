namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IUserBranchFacade
{
    Task<UserBranch?> GetByIdAsync(int userBranchId);
    Task<IEnumerable<UserBranch>> GetAllAsync();
    Task AddAsync(UserBranch entity);
    Task UpdateAsync(UserBranch entity);
    Task DeleteAsync(int userBranchId);
}
