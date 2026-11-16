using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IPermissionRepository
{
    Task<Permission?> GetByIdAsync(int permissionId);
    Task<IEnumerable<Permission>> GetAllAsync();
    Task AddAsync(Permission entity);
    Task UpdateAsync(Permission entity);
    Task DeleteAsync(int permissionId);
}
