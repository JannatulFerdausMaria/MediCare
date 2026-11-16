namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IDepartmentSpecialtyFacade
{
    Task<DepartmentSpecialty?> GetByIdAsync(int departmentId, int specialtyId);
    Task<IEnumerable<DepartmentSpecialty>> GetAllAsync();
    Task AddAsync(DepartmentSpecialty entity);
    Task UpdateAsync(DepartmentSpecialty entity);
    Task DeleteAsync(int departmentId, int specialtyId);
}
