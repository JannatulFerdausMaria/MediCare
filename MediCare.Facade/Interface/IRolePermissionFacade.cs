namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IRolePermissionFacade
{
    Task<RolePermission?> GetByIdAsync(int rolePermissionId);
    Task<IEnumerable<RolePermission>> GetAllAsync();
    Task AddAsync(RolePermission entity);
    Task UpdateAsync(RolePermission entity);
    Task DeleteAsync(int rolePermissionId);
}
