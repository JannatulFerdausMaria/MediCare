namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface ISystemSettingFacade
{
    Task<SystemSetting?> GetByIdAsync(int systemSettingId);
    Task<IEnumerable<SystemSetting>> GetAllAsync();
    Task AddAsync(SystemSetting entity);
    Task UpdateAsync(SystemSetting entity);
    Task DeleteAsync(int systemSettingId);
}
