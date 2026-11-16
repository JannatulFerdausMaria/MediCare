using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IRoleClaimRepository
{
    Task<RoleClaim?> GetByIdAsync(int id);
    Task<IEnumerable<RoleClaim>> GetAllAsync();
    Task AddAsync(RoleClaim entity);
    Task UpdateAsync(RoleClaim entity);
    Task DeleteAsync(int id);
}
