using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class SystemSettingFacade : ISystemSettingFacade
{
    private readonly ISystemSettingRepository _repository;

    public SystemSettingFacade(ISystemSettingRepository repository)
    {
        _repository = repository;
    }

    public Task<SystemSetting?> GetByIdAsync(int systemSettingId)
    {
        return _repository.GetByIdAsync(systemSettingId);
    }

    public Task<IEnumerable<SystemSetting>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(SystemSetting entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(SystemSetting entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int systemSettingId)
    {
        return _repository.DeleteAsync(systemSettingId);
    }
}
