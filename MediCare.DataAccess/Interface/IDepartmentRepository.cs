using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IDepartmentRepository
{
    Task<Department?> GetByIdAsync(int departmentId);
    Task<IEnumerable<Department>> GetAllAsync();
    Task AddAsync(Department entity);
    Task UpdateAsync(Department entity);
    Task DeleteAsync(int departmentId);
}
