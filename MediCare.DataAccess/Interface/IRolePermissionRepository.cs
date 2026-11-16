using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IRolePermissionRepository
{
    Task<RolePermission?> GetByIdAsync(int rolePermissionId);
    Task<IEnumerable<RolePermission>> GetAllAsync();
    Task AddAsync(RolePermission entity);
    Task UpdateAsync(RolePermission entity);
    Task DeleteAsync(int rolePermissionId);
}
