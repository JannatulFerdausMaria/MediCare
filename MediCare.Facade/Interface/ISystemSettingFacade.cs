namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;
using MediCare.Facade.Models;

public interface ISystemSettingFacade
{
    Task<SystemSetting?> GetByIdAsync(int systemSettingId);
    Task<IEnumerable<SystemSetting>> GetAllAsync();
    Task AddAsync(SystemSetting entity);
    Task UpdateAsync(SystemSetting entity);
    Task DeleteAsync(int systemSettingId);

    // ---------------- Read a value (Task 15, FR-59) ----------------
    // The value of an active row, or the default in SettingCatalog when there is no row / the row is inactive /
    // the value is not valid. These never throw, so a bad setting cannot stop a module.

    Task<int> GetIntAsync(string key);
    Task<decimal> GetDecimalAsync(string key);
    Task<bool> GetBoolAsync(string key);
    Task<string> GetStringAsync(string key);

    // ---------------- System Settings screen ----------------

    // Every known setting (with or without a row) + other rows of the table. Ordered by category.
    Task<List<SettingItem>> GetItemsAsync();

    Task<SettingItem?> GetItemAsync(string key);

    // Recent changes (AuditLog). key = null: all settings.
    Task<List<SettingChange>> GetHistoryAsync(string? key, int take);

    // Checks the value (type, range), then inserts / updates the row. isActive = false: the app uses the default.
    Task<SettingResult> SaveAsync(string key, string? value, bool isActive, string userId);

    // Puts the default value back (the row stays, so the change is in the audit log).
    Task<SettingResult> ResetAsync(string key, string userId);
}
