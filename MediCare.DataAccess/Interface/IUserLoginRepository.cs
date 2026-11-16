using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IUserLoginRepository
{
    Task<UserLogin?> GetByIdAsync(string loginProvider, string providerKey);
    Task<IEnumerable<UserLogin>> GetAllAsync();
    Task AddAsync(UserLogin entity);
    Task UpdateAsync(UserLogin entity);
    Task DeleteAsync(string loginProvider, string providerKey);
}
