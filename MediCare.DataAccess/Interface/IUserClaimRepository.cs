using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IUserClaimRepository
{
    Task<UserClaim?> GetByIdAsync(int id);
    Task<IEnumerable<UserClaim>> GetAllAsync();
    Task AddAsync(UserClaim entity);
    Task UpdateAsync(UserClaim entity);
    Task DeleteAsync(int id);
}
