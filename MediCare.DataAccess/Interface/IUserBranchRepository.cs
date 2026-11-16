using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IUserBranchRepository
{
    Task<UserBranch?> GetByIdAsync(int userBranchId);
    Task<IEnumerable<UserBranch>> GetAllAsync();
    Task AddAsync(UserBranch entity);
    Task UpdateAsync(UserBranch entity);
    Task DeleteAsync(int userBranchId);
}
