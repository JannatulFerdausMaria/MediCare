using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Audit &amp; Compliance (Task 14, FR-58): audit log viewer (filter, search, details, CSV export)
/// and explicit audit rows (login, logout, export).
/// </summary>
public class AuditLogFacade : IAuditLogFacade
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly IAuditLogRepository _repository;

    public AuditLogFacade(IAuditLogRepository repository)
    {
        _repository = repository;
    }

    public Task<AuditLog?> GetByIdAsync(long auditLogId) => _repository.GetByIdAsync(auditLogId);

    public Task<IEnumerable<AuditLog>> GetAllAsync() => _repository.GetAllAsync();

    public Task AddAsync(AuditLog entity) => _repository.AddAsync(entity);

    public async Task LogAsync(string? userId, string action, string entityName, string? entityId, object? newValues,
                               string? ipAddress, string? userAgent)
    {
        _repository.Add(new AuditLog
        {
            UserId = string.IsNullOrEmpty(userId) ? null : userId,
            Action = Cut(action, 100)!,
            EntityName = Cut(entityName, 150)!,
            EntityId = Cut(entityId, 150),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues, Json),
            IPAddress = Cut(ipAddress, 45),
            UserAgent = Cut(userAgent, 500),
            CreatedAt = DateTime.Now
        });

        await _repository.SaveAsync();
    }

    // ------------------------------------------------------------------ filter & scope

    public AuditFilter Normalize(AuditFilter? filter)
    {
        filter ??= new AuditFilter();

        var to = (filter.To ?? DateTime.Today).Date;
        var from = (filter.From ?? to.AddDays(-(AuditRules.DefaultDays - 1))).Date;

        if (from > to) (from, to) = (to, from);
        if ((to - from).TotalDays >= AuditRules.MaxDays) from = to.AddDays(-(AuditRules.MaxDays - 1));

        filter.From = from;
        filter.To = to;
        filter.Page = Math.Max(1, filter.Page);
        filter.Q = Clean(filter.Q);
        filter.User = Clean(filter.User);
        filter.Action = Clean(filter.Action);
        filter.Entity = Clean(filter.Entity);
        filter.EntityId = Clean(filter.EntityId);
        filter.Module = AuditModule.Entities.ContainsKey(filter.Module ?? "") ? filter.Module : null;

        return filter;
    }

    public async Task<AuditScope> GetScopeAsync(string userId, bool isAdministrator)
    {
        var branchNames = await _repository.GetBranchNamesAsync();

        if (isAdministrator)
        {
            return new AuditScope { All = true };
        }

        var branchIds = await _repository.GetActiveBranchIdsAsync(userId);
        var userIds = branchIds.Count > 0 ? await _repository.GetBranchUserIdsAsync(branchIds) : new List<string>();

        // A manager always sees their own actions.
        if (!userIds.Contains(userId)) userIds.Add(userId);

        return new AuditScope
        {
            BranchIds = branchIds,
            UserIds = userIds,
            BranchNames = branchIds.Select(id => branchNames.TryGetValue(id, out var n) ? n : "#" + id).OrderBy(n => n).ToList()
        };
    }

    // ------------------------------------------------------------------ list / details

    public async Task<AuditListModel> SearchAsync(AuditFilter filter, AuditScope scope)
    {
        var query = ToQuery(filter, scope);
        query.Skip = (filter.Page - 1) * AuditRules.PageSize;
        query.Take = AuditRules.PageSize;

        var (rows, total) = await _repository.SearchAsync(query);
        var branchNames = await _repository.GetBranchNamesAsync();

        return new AuditListModel
        {
            Filter = filter,
            Items = rows.Select(r => ToEntry(r, branchNames)).ToList(),
            Total = total,
            PageCount = Math.Max(1, (int)Math.Ceiling(total / (double)AuditRules.PageSize)),
            Actions = await _repository.GetActionsAsync(),
            Modules = AuditModule.All.ToList(),
            Scope = scope
        };
    }

    public async Task<AuditEntry?> GetEntryAsync(long auditLogId, AuditScope scope)
    {
        var query = new AuditQuery { AuditLogId = auditLogId, Scope = scope.All ? null : ToScopeQuery(scope), Take = 1 };
        var (rows, _) = await _repository.SearchAsync(query);

        return rows.Count == 0 ? null : ToEntry(rows[0], await _repository.GetBranchNamesAsync());
    }

    // ------------------------------------------------------------------ export

    public async Task<ReportTable> BuildExportAsync(AuditFilter filter, AuditScope scope)
    {
        var query = ToQuery(filter, scope);
        query.Take = AuditRules.MaxExportRows + 1;

        var (rows, _) = await _repository.SearchAsync(query);
        var branchNames = await _repository.GetBranchNamesAsync();

        var table = new ReportTable
        {
            Title = "Audit Log",
            FileName = $"audit-log_{filter.From:yyyyMMdd}-{filter.To:yyyyMMdd}",
            Truncated = rows.Count > AuditRules.MaxExportRows,
            Subtitle = { $"{filter.From:dd MMM yyyy} - {filter.To:dd MMM yyyy}" },
            Columns =
            {
                new ReportColumn("Id", true), new ReportColumn("Date & time"), new ReportColumn("User"),
                new ReportColumn("Email"), new ReportColumn("Action"), new ReportColumn("Module"),
                new ReportColumn("Record"), new ReportColumn("Record id"), new ReportColumn("Branch"),
                new ReportColumn("Changes"), new ReportColumn("IP address"), new ReportColumn("Old values"),
                new ReportColumn("New values")
            }
        };

        foreach (var row in rows.Take(AuditRules.MaxExportRows))
        {
            var e = ToEntry(row, branchNames);
            table.Rows.Add(new[]
            {
                e.AuditLogId.ToString(CultureInfo.InvariantCulture),
                e.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                e.UserDisplay, e.UserEmail ?? "", e.Action, e.Module, e.EntityName, e.EntityId ?? "",
                e.BranchName ?? "", e.Summary, e.IPAddress ?? "", e.OldValues ?? "", e.NewValues ?? ""
            });
        }

        if (table.Truncated)
        {
            table.Subtitle.Add($"Only the newest {AuditRules.MaxExportRows:N0} rows. Use a shorter date range for the rest.");
        }

        return table;
    }

    public byte[] ToCsv(ReportTable table) => ReportCsvWriter.Write(table);

    // ------------------------------------------------------------------ helpers

    private static AuditQuery ToQuery(AuditFilter filter, AuditScope scope)
    {
        IReadOnlyCollection<string>? entities = null;
        if (filter.Entity is not null) entities = new[] { filter.Entity };
        else if (filter.Module is not null) entities = AuditModule.Entities[filter.Module];

        return new AuditQuery
        {
            From = filter.From!.Value,
            To = filter.To!.Value,
            Text = filter.Q,
            User = filter.User,
            Action = filter.Action,
            EntityNames = entities,
            EntityId = filter.EntityId,
            Scope = scope.All ? null : ToScopeQuery(scope)
        };
    }

    private static AuditScopeQuery ToScopeQuery(AuditScope scope)
        => new() { BranchIds = scope.BranchIds, UserIds = scope.UserIds };

    private static AuditEntry ToEntry(AuditRow row, IReadOnlyDictionary<int, string> branchNames)
    {
        var log = row.Log;
        var oldMap = Parse(log.OldValues);
        var newMap = Parse(log.NewValues);

        string? branch = null;
        if (newMap.TryGetValue(AuditRules.BranchKey, out var b) && int.TryParse(b, out var branchId))
        {
            branch = branchNames.TryGetValue(branchId, out var name) ? name : "#" + branchId;
        }
        newMap.Remove(AuditRules.BranchKey);

        var changes = oldMap.Keys.Union(newMap.Keys)
            .Select(k => new AuditChange
            {
                Field = k,
                Old = oldMap.TryGetValue(k, out var o) ? o : null,
                New = newMap.TryGetValue(k, out var n) ? n : null
            })
            .ToList();

        return new AuditEntry
        {
            AuditLogId = log.AuditLogId,
            CreatedAt = log.CreatedAt,
            UserId = log.UserId,
            UserDisplay = log.UserId is null ? AuditRules.SystemUser : row.UserName ?? row.UserEmail ?? log.UserId,
            UserEmail = row.UserEmail,
            Action = log.Action,
            EntityName = log.EntityName,
            EntityId = log.EntityId,
            Module = AuditModule.Of(log.EntityName),
            IPAddress = log.IPAddress,
            UserAgent = log.UserAgent,
            BranchName = branch,
            OldValues = log.OldValues,
            NewValues = log.NewValues,
            Changes = changes,
            Summary = Summary(changes, oldMap.Count > 0 && newMap.Count > 0)
        };
    }

    // "Status: Pending → Confirmed; Fee: 500 → 600 (+2 more)"
    private static string Summary(List<AuditChange> changes, bool isUpdate)
    {
        var shown = (isUpdate ? changes.Where(c => c.Changed) : changes)
            .Where(c => c.Old is not null || c.New is not null)
            .ToList();

        var parts = shown.Take(3).Select(c =>
            isUpdate ? $"{c.Field}: {Short(c.Old) ?? "-"} → {Short(c.New) ?? "-"}" : $"{c.Field}: {Short(c.New ?? c.Old)}");

        var text = string.Join("; ", parts);
        if (shown.Count > 3) text += $" (+{shown.Count - 3} more)";
        return text;
    }

    // JSON object -> field: text. Anything else -> one "Value" field.
    private static Dictionary<string, string?> Parse(string? json)
    {
        var map = new Dictionary<string, string?>();
        if (string.IsNullOrWhiteSpace(json)) return map;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                map["Value"] = Text(doc.RootElement);
                return map;
            }

            foreach (var p in doc.RootElement.EnumerateObject())
            {
                map[p.Name] = Text(p.Value);
            }
        }
        catch (JsonException)
        {
            map["Value"] = json;
        }

        return map;
    }

    private static string? Text(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.String => e.GetString(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => e.GetRawText()
    };

    private static string? Short(string? text) => text is { Length: > 40 } ? text[..40] + "..." : text;

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static string? Cut(string? text, int max) => text is { } t && t.Length > max ? t[..max] : text;
}
