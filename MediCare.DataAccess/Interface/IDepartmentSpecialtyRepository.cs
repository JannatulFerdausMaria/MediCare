using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IDepartmentSpecialtyRepository
{
    Task<DepartmentSpecialty?> GetByIdAsync(int departmentId, int specialtyId);
    Task<IEnumerable<DepartmentSpecialty>> GetAllAsync();
    Task AddAsync(DepartmentSpecialty entity);
    Task UpdateAsync(DepartmentSpecialty entity);
    Task DeleteAsync(int departmentId, int specialtyId);
}
