using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class DoctorBranchDepartmentFacade : IDoctorBranchDepartmentFacade
{
    private readonly IDoctorBranchDepartmentRepository _repository;

    public DoctorBranchDepartmentFacade(IDoctorBranchDepartmentRepository repository)
    {
        _repository = repository;
    }

    public Task<DoctorBranchDepartment?> GetByIdAsync(int doctorBranchDepartmentId)
    {
        return _repository.GetByIdAsync(doctorBranchDepartmentId);
    }

    public Task<IEnumerable<DoctorBranchDepartment>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(DoctorBranchDepartment entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(DoctorBranchDepartment entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int doctorBranchDepartmentId)
    {
        return _repository.DeleteAsync(doctorBranchDepartmentId);
    }
}
