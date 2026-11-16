namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IRoleFacade
{
    Task<Role?> GetByIdAsync(string id);
    Task<IEnumerable<Role>> GetAllAsync();
    Task AddAsync(Role entity);
    Task UpdateAsync(Role entity);
    Task DeleteAsync(string id);
}
