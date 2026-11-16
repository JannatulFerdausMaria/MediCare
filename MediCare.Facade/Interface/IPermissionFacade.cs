namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IPermissionFacade
{
    Task<Permission?> GetByIdAsync(int permissionId);
    Task<IEnumerable<Permission>> GetAllAsync();
    Task AddAsync(Permission entity);
    Task UpdateAsync(Permission entity);
    Task DeleteAsync(int permissionId);
}
