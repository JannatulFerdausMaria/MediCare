using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IDoctorBranchDepartmentRepository
{
    Task<DoctorBranchDepartment?> GetByIdAsync(int doctorBranchDepartmentId);
    Task<IEnumerable<DoctorBranchDepartment>> GetAllAsync();
    Task AddAsync(DoctorBranchDepartment entity);
    Task UpdateAsync(DoctorBranchDepartment entity);
    Task DeleteAsync(int doctorBranchDepartmentId);
}
