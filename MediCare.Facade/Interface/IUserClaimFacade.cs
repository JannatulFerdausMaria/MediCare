namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IUserClaimFacade
{
    Task<UserClaim?> GetByIdAsync(int id);
    Task<IEnumerable<UserClaim>> GetAllAsync();
    Task AddAsync(UserClaim entity);
    Task UpdateAsync(UserClaim entity);
    Task DeleteAsync(int id);
}
