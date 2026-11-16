namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IDepartmentFacade
{
    Task<Department?> GetByIdAsync(int departmentId);
    Task<IEnumerable<Department>> GetAllAsync();
    Task AddAsync(Department entity);
    Task UpdateAsync(Department entity);
    Task DeleteAsync(int departmentId);
}
