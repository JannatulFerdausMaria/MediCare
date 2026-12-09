using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// System Settings list (Task 15): all settings grouped by category + recent changes.
/// </summary>
public class SystemSettingListViewModel
{
    public List<SettingItem> Items { get; set; } = new();
    public List<SettingChange> History { get; set; } = new();

    // Only System Administrator can change. Branch Manager sees the screen read-only.
    public bool CanEdit { get; set; }

    // Filter: one category, or all.
    public string? Category { get; set; }
}

/// <summary>
/// Edit one setting (Task 15).
/// </summary>
public class SystemSettingEditViewModel
{
    public SettingItem Item { get; set; } = new();
    public List<SettingChange> History { get; set; } = new();

    // What the admin typed (kept when the save fails).
    public string? Value { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Error { get; set; }
}
