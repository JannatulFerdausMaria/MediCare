using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace MediCare.DataAccess.Audit;

/// <summary>
/// Audit &amp; Compliance (Task 14, FR-58).
/// Writes one AuditLog row for every create / update / deactivate / delete / status change of the
/// important tables, without touching each facade. Works for every SaveChanges of ApplicationDbContext.
///
///  - Update: only the changed columns are saved (OldValues / NewValues as JSON).
///  - IsActive true -> false is written as "{Entity}Deactivated", Status change as "{Entity}StatusChanged".
///  - Passwords, security stamps and encrypted settings are never written.
///  - Tables that already write their own audit rows (Invoice, Payment, Refund, Prescription, ClinicalNote,
///    NotificationTemplate, Feedback, UserBranch) are skipped here, so their History screens stay the same.
///  - The branch of the row is added as "_branch" at the end of NewValues, so a Branch Manager can see it.
///  - The audit rows are saved right after the main save. If writing the audit fails the main work is
///    NOT undone (the error is written to the app log).
/// </summary>
public sealed class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    // Tables audited automatically.
    private static readonly HashSet<Type> Audited = new()
    {
        typeof(ApplicationUser), typeof(UserRole), typeof(Role), typeof(RolePermission), typeof(Permission),
        typeof(Branch), typeof(Department), typeof(BranchDepartment), typeof(BranchHoliday), typeof(BranchWorkingHour),
        typeof(BranchService), typeof(DepartmentSpecialty),
        typeof(Doctor), typeof(Specialty), typeof(DoctorSpecialty), typeof(DoctorBranchDepartment),
        typeof(DoctorSchedule), typeof(ScheduleException),
        typeof(Patient), typeof(InsurancePolicy), typeof(InsuranceClaim),
        typeof(Appointment), typeof(AppointmentWaitlist), typeof(QueueToken),
        typeof(Consultation), typeof(VitalSign), typeof(Referral),
        typeof(SystemSetting)
    };

    // Never written / not a real change.
    private static readonly HashSet<string> Ignored = new(StringComparer.Ordinal)
    {
        "CreatedAt", "UpdatedAt", "RowVersion", "ConcurrencyStamp", "SecurityStamp",
        "NormalizedEmail", "NormalizedUserName", "NormalizedName", "AccessFailedCount", "LockoutEnd"
    };

    // Written only as "(changed)".
    private static readonly HashSet<string> Secret = new(StringComparer.Ordinal) { "PasswordHash" };

    // Used to find the branch of a row.
    private static readonly string[] BranchHints =
        { "BranchId", "BranchDepartmentId", "DoctorBranchDepartmentId", "ScheduleSlotId", "AppointmentId",
          "ToDoctorBranchDepartmentId", "FromDoctorBranchDepartmentId",     // Referral (Task 17)
          "InvoiceId" };                                                    // Insurance claim (Task 18)

    private const int MaxValueLength = 1000;

    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // Bangla names stay readable in the database
    };

    private readonly IAuditUserProvider _userProvider;
    private readonly ILogger<AuditSaveChangesInterceptor> _logger;
    private readonly ConditionalWeakTable<DbContext, List<PendingAudit>> _pending = new();

    public AuditSaveChangesInterceptor(IAuditUserProvider userProvider, ILogger<AuditSaveChangesInterceptor> logger)
    {
        _userProvider = userProvider;
        _logger = logger;
    }

    // ------------------------------------------------------------------ hooks

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Capture(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        WriteAsync(eventData.Context, CancellationToken.None).GetAwaiter().GetResult();
        return result;
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
        CancellationToken cancellationToken = default)
    {
        await WriteAsync(eventData.Context, cancellationToken);
        return result;
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (eventData.Context is not null) _pending.Remove(eventData.Context);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null) _pending.Remove(eventData.Context);
        return Task.CompletedTask;
    }

    // ------------------------------------------------------------------ step 1: before save

    private void Capture(DbContext? context)
    {
        if (context is null) return;

        try
        {
            context.ChangeTracker.DetectChanges();
            var list = new List<PendingAudit>();

            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (!Audited.Contains(entry.Metadata.ClrType)) continue;

                var pending = entry.State switch
                {
                    EntityState.Added => ForAdded(entry),
                    EntityState.Modified => ForModified(entry),
                    EntityState.Deleted => ForDeleted(entry),
                    _ => null
                };

                if (pending is not null) list.Add(pending);
            }

            _pending.AddOrUpdate(context, list);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Audit: could not read the changes.");
            _pending.Remove(context);
        }
    }

    private static PendingAudit ForAdded(EntityEntry entry)
    {
        var values = new Dictionary<string, object?>();
        foreach (var p in entry.Properties)
        {
            if (Skip(p) || p.Metadata.IsPrimaryKey() && p.IsTemporary) continue;
            values[p.Metadata.Name] = Value(entry, p.Metadata.Name, p.CurrentValue);
        }

        var name = entry.Metadata.ClrType.Name;
        return new PendingAudit(entry, entry.Entity is UserRole ? AuditAction.RoleAssigned : name + AuditAction.Created,
            name, null, values, Hints(entry, original: false));
    }

    private static PendingAudit? ForModified(EntityEntry entry)
    {
        var oldValues = new Dictionary<string, object?>();
        var newValues = new Dictionary<string, object?>();

        foreach (var p in entry.Properties)
        {
            if (!p.IsModified || Skip(p) || Equals(p.OriginalValue, p.CurrentValue)) continue;

            var name = p.Metadata.Name;
            if (p.OriginalValue is byte[] a && p.CurrentValue is byte[] b && a.SequenceEqual(b)) continue;

            oldValues[name] = Secret.Contains(name) ? (p.OriginalValue is null ? null : "(old, hidden)") : Value(entry, name, p.OriginalValue);
            newValues[name] = Value(entry, name, p.CurrentValue);
        }

        if (newValues.Count == 0) return null;   // only CreatedAt / UpdatedAt / stamps changed

        var entity = entry.Metadata.ClrType.Name;
        string action;

        if (newValues.TryGetValue("IsActive", out var active) && active is bool isActive)
            action = entity + (isActive ? AuditAction.Activated : AuditAction.Deactivated);
        else if (newValues.ContainsKey("Status"))
            action = entity + AuditAction.StatusChanged;
        else
            action = entity + AuditAction.Updated;

        // Keep the status in the row even if only other columns changed, it helps when reading the log.
        if (!newValues.ContainsKey("Status") && entry.Metadata.FindProperty("Status") is not null)
            newValues["Status"] = entry.Property("Status").CurrentValue;

        return new PendingAudit(entry, action, entity, KeyOf(entry), newValues, Hints(entry, original: true))
        {
            OldValues = oldValues
        };
    }

    private static PendingAudit ForDeleted(EntityEntry entry)
    {
        var values = new Dictionary<string, object?>();
        foreach (var p in entry.Properties)
        {
            if (Skip(p)) continue;
            values[p.Metadata.Name] = Value(entry, p.Metadata.Name, p.OriginalValue);
        }

        var name = entry.Metadata.ClrType.Name;
        return new PendingAudit(entry, entry.Entity is UserRole ? AuditAction.RoleRemoved : name + AuditAction.Deleted,
            name, KeyOf(entry), new Dictionary<string, object?>(), Hints(entry, original: true))
        {
            OldValues = values
        };
    }

    // ------------------------------------------------------------------ step 2: after save

    private async Task WriteAsync(DbContext? context, CancellationToken cancellationToken)
    {
        if (context is null || !_pending.TryGetValue(context, out var list)) return;
        _pending.Remove(context);
        if (list.Count == 0) return;

        var logs = new List<AuditLog>();

        try
        {
            var actor = _userProvider.GetCurrent();
            var now = DateTime.Now;

            foreach (var item in list)
            {
                // A new row gets its id from the database during the save, read it now.
                var entityId = item.EntityId ?? KeyOf(item.Entry);
                if (item.Entry.State != EntityState.Detached)
                {
                    foreach (var hint in BranchHints)
                    {
                        if (item.Entry.Metadata.FindProperty(hint) is not null)
                            item.Hints[hint] = item.Entry.Property(hint).CurrentValue;
                    }
                }

                var branchId = context is ApplicationDbContext db ? await BranchOfAsync(db, item.Hints, cancellationToken) : null;
                if (branchId.HasValue) item.NewValues[AuditRules.BranchKey] = branchId.Value;

                logs.Add(new AuditLog
                {
                    UserId = actor.UserId,
                    Action = Cut(item.Action, 100)!,
                    EntityName = Cut(item.EntityName, 150)!,
                    EntityId = Cut(entityId, 150),
                    OldValues = item.OldValues is { Count: > 0 } ? JsonSerializer.Serialize(item.OldValues, Json) : null,
                    NewValues = item.NewValues.Count > 0 ? JsonSerializer.Serialize(item.NewValues, Json) : null,
                    IPAddress = Cut(actor.IpAddress, 45),
                    UserAgent = Cut(actor.UserAgent, 500),
                    CreatedAt = now
                });
            }

            context.Set<AuditLog>().AddRange(logs);

            // acceptAllChangesOnSuccess = false leaves other rows unsaved: then the audit rows go with the next save.
            var otherChanges = context.ChangeTracker.Entries()
                .Any(e => e.Entity is not AuditLog && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);

            if (!otherChanges)
                await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Audit: could not write {Count} audit row(s).", list.Count);

            // Do not let a broken audit row block the next save of this request.
            foreach (var log in logs)
            {
                var e = context.Entry(log);
                if (e.State == EntityState.Added) e.State = EntityState.Detached;
            }
        }
    }

    private static async Task<int?> BranchOfAsync(ApplicationDbContext db, Dictionary<string, object?> hints, CancellationToken ct)
    {
        if (Int(hints, "BranchId") is { } branchId) return branchId;

        if (Int(hints, "BranchDepartmentId") is { } bdId)
            return await db.BranchDepartments.AsNoTracking()
                .Where(x => x.BranchDepartmentId == bdId).Select(x => (int?)x.BranchId).FirstOrDefaultAsync(ct);

        if (Int(hints, "DoctorBranchDepartmentId") is { } dbdId)
            return await db.DoctorBranchDepartments.AsNoTracking()
                .Where(x => x.DoctorBranchDepartmentId == dbdId).Select(x => (int?)x.BranchDepartment!.BranchId).FirstOrDefaultAsync(ct);

        // Referral (Task 17): the branch it was sent to, else the branch it came from.
        if ((Int(hints, "ToDoctorBranchDepartmentId") ?? Int(hints, "FromDoctorBranchDepartmentId")) is { } refAssignmentId)
            return await db.DoctorBranchDepartments.AsNoTracking()
                .Where(x => x.DoctorBranchDepartmentId == refAssignmentId).Select(x => (int?)x.BranchDepartment!.BranchId).FirstOrDefaultAsync(ct);

        if (Long(hints, "ScheduleSlotId") is { } slotId)
            return await db.ScheduleSlots.AsNoTracking()
                .Where(x => x.ScheduleSlotId == slotId)
                .Select(x => (int?)x.DoctorBranchDepartment.BranchDepartment!.BranchId).FirstOrDefaultAsync(ct);

        // Insurance claim (Task 18): the branch of its invoice.
        if (Long(hints, "InvoiceId") is { } invoiceId)
            return await db.Invoices.AsNoTracking()
                .Where(x => x.InvoiceId == invoiceId).Select(x => (int?)x.BranchId).FirstOrDefaultAsync(ct);

        if (Long(hints, "AppointmentId") is { } appointmentId)
            return await db.Appointments.AsNoTracking()
                .Where(x => x.AppointmentId == appointmentId)
                .Select(x => (int?)x.ScheduleSlot.DoctorBranchDepartment.BranchDepartment!.BranchId).FirstOrDefaultAsync(ct);

        return null;
    }

    // ------------------------------------------------------------------ helpers

    private static bool Skip(PropertyEntry p)
        => Ignored.Contains(p.Metadata.Name) || p.Metadata.ClrType == typeof(byte[]) || p.Metadata.IsShadowProperty();

    private static object? Value(EntityEntry entry, string name, object? value)
    {
        if (value is null) return null;
        if (Secret.Contains(name)) return "(set, hidden)";

        // Encrypted setting values are never copied into the log.
        if (name == nameof(SystemSetting.SettingValue) && entry.Entity is SystemSetting { IsEncrypted: true }) return "(hidden)";

        return value switch
        {
            string s => s.Length > MaxValueLength ? s[..MaxValueLength] + "..." : s,
            DateTime d => d.ToString(d.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss"),
            DateOnly d => d.ToString("yyyy-MM-dd"),
            TimeOnly t => t.ToString("HH:mm"),
            TimeSpan t => t.ToString(@"hh\:mm"),
            _ => value
        };
    }

    private static string? KeyOf(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey();
        if (key is null) return null;

        var parts = key.Properties.Select(p => entry.Property(p.Name).CurrentValue ?? entry.Property(p.Name).OriginalValue);
        var text = string.Join(",", parts.Select(v => v?.ToString()));

        // Composite key of UserRole is "userId,roleId": easier to read as is.
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static Dictionary<string, object?> Hints(EntityEntry entry, bool original)
    {
        var hints = new Dictionary<string, object?>();
        foreach (var name in BranchHints)
        {
            if (entry.Metadata.FindProperty(name) is null) continue;
            var p = entry.Property(name);
            hints[name] = original ? p.OriginalValue : p.CurrentValue;
        }
        return hints;
    }

    private static int? Int(Dictionary<string, object?> hints, string name)
        => hints.TryGetValue(name, out var v) && v is int i && i > 0 ? i : null;

    private static long? Long(Dictionary<string, object?> hints, string name)
        => hints.TryGetValue(name, out var v) ? v switch { long l when l > 0 => l, int i when i > 0 => i, _ => null } : null;

    private static string? Cut(string? text, int max) => text is { } t && t.Length > max ? t[..max] : text;

    private sealed class PendingAudit
    {
        public PendingAudit(EntityEntry entry, string action, string entityName, string? entityId,
            Dictionary<string, object?> newValues, Dictionary<string, object?> hints)
        {
            Entry = entry;
            Action = action;
            EntityName = entityName;
            EntityId = entityId;
            NewValues = newValues;
            Hints = hints;
        }

        public EntityEntry Entry { get; }
        public string Action { get; }
        public string EntityName { get; }
        public string? EntityId { get; }
        public Dictionary<string, object?>? OldValues { get; init; }
        public Dictionary<string, object?> NewValues { get; }
        public Dictionary<string, object?> Hints { get; }
    }
}
