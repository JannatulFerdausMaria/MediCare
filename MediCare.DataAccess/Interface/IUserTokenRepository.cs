using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IUserTokenRepository
{
    Task<UserToken?> GetByIdAsync(string userId, string loginProvider, string name);
    Task<IEnumerable<UserToken>> GetAllAsync();
    Task AddAsync(UserToken entity);
    Task UpdateAsync(UserToken entity);
    Task DeleteAsync(string userId, string loginProvider, string name);
}
