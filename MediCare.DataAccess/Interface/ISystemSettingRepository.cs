using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.DataAccess.Models;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface ISystemSettingRepository
{
    Task<SystemSetting?> GetByIdAsync(int systemSettingId);
    Task<IEnumerable<SystemSetting>> GetAllAsync();
    Task AddAsync(SystemSetting entity);
    Task UpdateAsync(SystemSetting entity);
    Task DeleteAsync(int systemSettingId);

    // ---------------- System Configuration (Task 15, FR-59) ----------------

    // All rows with the name of the user who changed them last (no tracking).
    Task<List<SystemSetting>> GetAllWithUserAsync();

    // One row by key (tracked, for update). Key match ignores case.
    Task<SystemSetting?> GetByKeyAsync(string settingKey);

    // Key -> value of every active, not encrypted row (used by the settings cache).
    Task<Dictionary<string, string?>> GetActiveValuesAsync();

    // Latest audit rows of the SystemSetting table (all settings, or one setting when settingId is given).
    Task<List<AuditRow>> GetHistoryAsync(int? settingId, int take);

    // Insert (Add) or save changes of a tracked row. The audit row is written by the audit interceptor (Task 14).
    Task SaveAsync(SystemSetting entity, bool isNew);
}
