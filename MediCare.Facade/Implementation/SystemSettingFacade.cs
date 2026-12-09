using System.Globalization;
using System.Text.Json;
using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// System Configuration (Task 15, FR-59): policies, limits and feature switches kept in the SystemSetting table.
///  - Other modules read values with GetIntAsync / GetBoolAsync ... (default from SettingCatalog when no row).
///  - Values are cached for SettingRules.CacheSeconds; a save on the screen clears the cache at once.
///  - Every insert / change is written to AuditLog by the audit interceptor (Task 14): SystemSettingCreated /
///    SystemSettingUpdated / SystemSettingDeactivated, with old and new value, user and IP.
/// </summary>
public class SystemSettingFacade : ISystemSettingFacade
{
    private readonly ISystemSettingRepository _repository;
    private readonly SystemSettingCache _cache;

    public SystemSettingFacade(ISystemSettingRepository repository, SystemSettingCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<SystemSetting?> GetByIdAsync(int systemSettingId) => _repository.GetByIdAsync(systemSettingId);

    public Task<IEnumerable<SystemSetting>> GetAllAsync() => _repository.GetAllAsync();

    public async Task AddAsync(SystemSetting entity)
    {
        await _repository.AddAsync(entity);
        _cache.Clear();
    }

    public async Task UpdateAsync(SystemSetting entity)
    {
        await _repository.UpdateAsync(entity);
        _cache.Clear();
    }

    public async Task DeleteAsync(int systemSettingId)
    {
        await _repository.DeleteAsync(systemSettingId);
        _cache.Clear();
    }

    // ---------------- Read a value ----------------

    public async Task<int> GetIntAsync(string key)
    {
        var text = await ValidValueAsync(key);
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }

    public async Task<decimal> GetDecimalAsync(string key)
    {
        var text = await ValidValueAsync(key);
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0m;
    }

    public async Task<bool> GetBoolAsync(string key)
    {
        var text = await ValidValueAsync(key);
        return string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<string> GetStringAsync(string key)
    {
        return await ValidValueAsync(key) ?? string.Empty;
    }

    // Row value if it is valid for the definition, otherwise the default.
    private async Task<string?> ValidValueAsync(string key)
    {
        var definition = SettingCatalog.Find(key);
        var values = await ValuesAsync();
        values.TryGetValue(key, out var stored);

        if (definition is null)
        {
            return stored;
        }

        if (stored is not null)
        {
            var normalized = SettingRules.Normalize(definition.DataType, stored, definition.Min, definition.Max,
                                                    definition.MaxLength, out var error);
            if (error is null) return normalized;
        }

        return definition.DefaultValue;
    }

    private async Task<IReadOnlyDictionary<string, string?>> ValuesAsync()
    {
        var cached = _cache.Get(SettingRules.CacheSeconds);

        if (cached is not null)
        {
            return cached;
        }

        try
        {
            var values = await _repository.GetActiveValuesAsync();
            _cache.Set(values);
            return values;
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or Microsoft.Data.SqlClient.SqlException)
        {
            // Database not reachable for a moment: use the defaults, try again next time.
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        }
    }

    // ---------------- Screen ----------------

    public async Task<List<SettingItem>> GetItemsAsync()
    {
        var rows = await _repository.GetAllWithUserAsync();
        var byKey = new Dictionary<string, SystemSetting>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            byKey.TryAdd(row.SettingKey, row);
        }

        var items = new List<SettingItem>();

        foreach (var definition in SettingCatalog.All)
        {
            byKey.TryGetValue(definition.Key, out var row);
            items.Add(ToItem(definition, row));
            byKey.Remove(definition.Key);
        }

        // Rows typed directly in the table (not used by the app, shown under "Other").
        foreach (var row in byKey.Values.OrderBy(r => r.SettingKey))
        {
            items.Add(ToItem(null, row));
        }

        return items
            .OrderBy(i => CategoryOrder(i.Category))
            .ToList();
    }

    public async Task<SettingItem?> GetItemAsync(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;

        var definition = SettingCatalog.Find(key);
        var row = await _repository.GetByKeyAsync(key);

        if (definition is null && row is null) return null;

        if (row is not null)
        {
            // Name of the user who changed it last.
            row = (await _repository.GetAllWithUserAsync()).FirstOrDefault(r => r.SystemSettingId == row.SystemSettingId) ?? row;
        }

        return ToItem(definition, row);
    }

    public async Task<List<SettingChange>> GetHistoryAsync(string? key, int take)
    {
        int? settingId = null;

        if (key is not null)
        {
            var row = await _repository.GetByKeyAsync(key);
            if (row is null) return new List<SettingChange>();
            settingId = row.SystemSettingId;
        }

        var keysById = (await _repository.GetAllWithUserAsync())
            .ToDictionary(r => r.SystemSettingId.ToString(), r => r);

        var audits = await _repository.GetHistoryAsync(settingId, Math.Clamp(take, 1, 200));
        var result = new List<SettingChange>();

        foreach (var audit in audits)
        {
            var log = audit.Log;
            var oldValues = Parse(log.OldValues);
            var newValues = Parse(log.NewValues);

            keysById.TryGetValue(log.EntityId ?? "", out var row);
            var settingKey = row?.SettingKey ?? Read(newValues, nameof(SystemSetting.SettingKey)) ?? Read(oldValues, nameof(SystemSetting.SettingKey));
            var definition = SettingCatalog.Find(settingKey);
            var dataType = definition?.DataType ?? row?.DataType ?? SettingDataType.String;

            result.Add(new SettingChange
            {
                AuditLogId = log.AuditLogId,
                CreatedAt = log.CreatedAt,
                Action = log.Action,
                SettingKey = settingKey,
                Label = definition?.Label ?? settingKey,
                OldValue = Describe(oldValues, dataType),
                NewValue = Describe(newValues, dataType),
                UserDisplay = log.UserId is null ? "System" : (audit.UserName ?? audit.UserEmail ?? log.UserId),
                IPAddress = log.IPAddress
            });
        }

        return result;
    }

    public async Task<SettingResult> SaveAsync(string key, string? value, bool isActive, string userId)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > SettingRules.MaxKeyLength)
        {
            return SettingResult.Fail("Setting not found.");
        }

        var definition = SettingCatalog.Find(key);
        var row = await _repository.GetByKeyAsync(key);

        if (definition is null && row is null)
        {
            return SettingResult.Fail("Setting not found.");
        }

        if (row is { IsEncrypted: true })
        {
            return SettingResult.Fail("This setting is encrypted. Change it in the database / secrets, not on this screen.");
        }

        var dataType = definition?.DataType ?? (SettingDataType.All.Contains(row!.DataType) ? row.DataType : SettingDataType.String);
        var normalized = SettingRules.Normalize(dataType, value, definition?.Min, definition?.Max,
                                                definition?.MaxLength ?? SettingRules.MaxValueLength, out var error);

        if (error is not null)
        {
            return SettingResult.Fail($"{definition?.Label ?? key}: {error}");
        }

        var now = DateTime.Now;
        var isNew = row is null;

        if (row is null)
        {
            row = new SystemSetting
            {
                SettingKey = definition!.Key,
                Category = definition.Category,
                DataType = definition.DataType,
                Description = Cut(definition.Label + ". " + definition.Description, 500),
                IsEncrypted = false
            };
        }
        else if (row.SettingValue == normalized && row.IsActive == isActive)
        {
            return SettingResult.Ok("Nothing changed.");
        }

        row.SettingValue = normalized;
        row.IsActive = isActive;
        row.UpdatedByUserId = userId;
        row.UpdatedAt = now;

        // Keep type / group in line with the app (a row typed by hand may have them wrong).
        if (definition is not null)
        {
            row.DataType = definition.DataType;
            row.Category = definition.Category;
        }

        try
        {
            await _repository.SaveAsync(row, isNew);
        }
        catch (DbUpdateException)
        {
            return SettingResult.Fail("Could not save. Someone may have changed this setting at the same moment. Please try again.");
        }
        finally
        {
            _cache.Clear();
        }

        var label = definition?.Label ?? row.SettingKey;
        return SettingResult.Ok(isActive
            ? $"Saved: {label} = {SettingRules.Display(dataType, normalized)}."
            : $"Saved: {label} is off, the default value is used.");
    }

    public async Task<SettingResult> ResetAsync(string key, string userId)
    {
        var definition = SettingCatalog.Find(key);

        if (definition is null)
        {
            return SettingResult.Fail("Only built-in settings have a default value.");
        }

        var result = await SaveAsync(definition.Key, definition.DefaultValue, true, userId);

        return result.Success
            ? SettingResult.Ok($"{definition.Label} is back to the default ({SettingRules.Display(definition.DataType, definition.DefaultValue)}).")
            : result;
    }

    // ---------------- Helpers ----------------

    private static SettingItem ToItem(SettingDefinition? definition, SystemSetting? row)
    {
        var item = new SettingItem
        {
            Key = definition?.Key ?? row!.SettingKey,
            Category = definition?.Category ?? SettingCategory.Other,
            DataType = definition?.DataType ?? (SettingDataType.All.Contains(row!.DataType) ? row.DataType : SettingDataType.String),
            Label = definition?.Label ?? row!.SettingKey,
            Description = definition?.Description ?? row?.Description,
            Unit = definition?.Unit,
            Min = definition?.Min,
            Max = definition?.Max,
            MaxLength = definition?.MaxLength ?? SettingRules.MaxValueLength,
            DefaultValue = definition?.DefaultValue,
            IsKnown = definition is not null,
            SystemSettingId = row?.SystemSettingId,
            IsActive = row?.IsActive ?? false,
            IsEncrypted = row?.IsEncrypted ?? false,
            UpdatedAt = row?.UpdatedAt,
            UpdatedBy = row?.UpdatedByUser?.FullName ?? row?.UpdatedByUser?.Email
        };

        if (definition is null)
        {
            item.Value = row!.SettingValue;
        }
        else if (row is { IsActive: true, IsEncrypted: false })
        {
            var normalized = SettingRules.Normalize(definition.DataType, row.SettingValue, definition.Min, definition.Max,
                                                    definition.MaxLength, out var error);
            item.Value = error is null ? normalized : definition.DefaultValue;
        }
        else
        {
            // No row, inactive row or encrypted row: the app uses the default.
            item.Value = definition.DefaultValue;
        }

        return item;
    }

    private static int CategoryOrder(string category)
    {
        var i = Array.IndexOf(SettingCategory.All, category);
        return i < 0 ? SettingCategory.All.Length : i;
    }

    private static Dictionary<string, string?> Parse(string? json)
    {
        var map = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(json)) return map;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return map;

            foreach (var p in doc.RootElement.EnumerateObject())
            {
                map[p.Name] = p.Value.ValueKind switch
                {
                    JsonValueKind.Null => null,
                    JsonValueKind.String => p.Value.GetString(),
                    _ => p.Value.GetRawText()
                };
            }
        }
        catch (JsonException)
        {
            // Not JSON: nothing to show.
        }

        return map;
    }

    private static string? Read(Dictionary<string, string?> map, string name)
        => map.TryGetValue(name, out var v) ? v : null;

    // "5" / "On" / "Off (default used)" for the history table.
    private static string? Describe(Dictionary<string, string?> values, string dataType)
    {
        if (values.Count == 0) return null;

        var parts = new List<string>();

        if (values.TryGetValue(nameof(SystemSetting.SettingValue), out var value))
        {
            parts.Add(value == SettingRules.HiddenValue ? value : SettingRules.Display(dataType, value));
        }

        if (values.TryGetValue(nameof(SystemSetting.IsActive), out var active))
        {
            parts.Add(string.Equals(active, "true", StringComparison.OrdinalIgnoreCase) ? "row active" : "row inactive (default used)");
        }

        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    private static string Cut(string text, int max) => text.Length <= max ? text : text[..max];
}
