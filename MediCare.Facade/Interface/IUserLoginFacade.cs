namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IUserLoginFacade
{
    Task<UserLogin?> GetByIdAsync(string loginProvider, string providerKey);
    Task<IEnumerable<UserLogin>> GetAllAsync();
    Task AddAsync(UserLogin entity);
    Task UpdateAsync(UserLogin entity);
    Task DeleteAsync(string loginProvider, string providerKey);
}
