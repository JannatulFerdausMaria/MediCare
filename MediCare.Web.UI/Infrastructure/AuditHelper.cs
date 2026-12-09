using System.Globalization;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Small helpers for the audit log screens (Task 14).
/// </summary>
public static class AuditHelper
{
    // The filter as URL values, so paging and export keep the same filter.
    public static Dictionary<string, string> RouteValues(AuditFilter filter, int? page = null)
    {
        var values = new Dictionary<string, string>
        {
            ["From"] = filter.From?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
            ["To"] = filter.To?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? ""
        };

        if (filter.Q is not null) values["Q"] = filter.Q;
        if (filter.User is not null) values["User"] = filter.User;
        if (filter.Module is not null) values["Module"] = filter.Module;
        if (filter.Action is not null) values["Action"] = filter.Action;
        if (filter.Entity is not null) values["Entity"] = filter.Entity;
        if (filter.EntityId is not null) values["EntityId"] = filter.EntityId;
        if (page.HasValue) values["Page"] = page.Value.ToString(CultureInfo.InvariantCulture);

        return values;
    }

    // Long values are cut in the table; the full value is in the tooltip / details page.
    public static string Short(string? text, int max = 60)
        => string.IsNullOrEmpty(text) ? "" : text.Length > max ? text[..max] + "..." : text;
}
