using MediCare.Framework;

namespace MediCare.Facade.Models;

/// <summary>
/// One setting as the System Settings screen shows it (FR-59):
/// the known definition (if any) joined with its SystemSetting row (if any).
/// </summary>
public class SettingItem
{
    public string Key { get; set; } = string.Empty;
    public string Category { get; set; } = SettingCategory.Other;
    public string DataType { get; set; } = SettingDataType.String;
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Unit { get; set; }
    public decimal? Min { get; set; }
    public decimal? Max { get; set; }
    public int MaxLength { get; set; } = SettingRules.MaxValueLength;

    // Value the app uses now (row value when the row is active, otherwise the default).
    public string? Value { get; set; }
    public string? DefaultValue { get; set; }

    // Row data (null / false when there is no row yet).
    public int? SystemSettingId { get; set; }
    public bool HasRow => SystemSettingId.HasValue;
    public bool IsActive { get; set; }
    public bool IsEncrypted { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // true = defined in SettingCatalog (the app reads it). false = a row typed directly in the table.
    public bool IsKnown { get; set; }

    public bool UsesDefault => IsKnown && (!HasRow || !IsActive);
    public bool IsChanged => IsKnown && !UsesDefault && Value != DefaultValue;
    public bool CanEdit => !IsEncrypted;

    public string DisplayValue => IsEncrypted ? SettingRules.HiddenValue : SettingRules.Display(DataType, Value);
    public string? DisplayDefault => DefaultValue is null ? null : SettingRules.Display(DataType, DefaultValue);

    public string? RangeText
    {
        get
        {
            if (DataType is not (SettingDataType.Int or SettingDataType.Decimal) || (Min is null && Max is null)) return null;
            return $"{Min:0.##} – {Max:0.##}{(Unit is null ? "" : " " + Unit)}";
        }
    }
}

/// <summary>
/// One recent change of a setting (from AuditLog, written by the Task 14 interceptor).
/// </summary>
public class SettingChange
{
    public long AuditLogId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? SettingKey { get; set; }
    public string? Label { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string UserDisplay { get; set; } = string.Empty;
    public string? IPAddress { get; set; }
}

/// <summary>
/// Result of save / reset. Success = false means nothing was saved.
/// </summary>
public class SettingResult
{
    public bool Success { get; private set; }
    public string Message { get; private set; } = string.Empty;

    public static SettingResult Ok(string message) => new() { Success = true, Message = message };
    public static SettingResult Fail(string message) => new() { Success = false, Message = message };
}
