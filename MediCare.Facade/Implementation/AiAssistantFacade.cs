using System.Text.Json;
using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using MediCare.Facade.AI;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.Extensions.Logging;

namespace MediCare.Facade.Implementation;

/// <summary>
/// MediCare AI Assistant (Task 16). See IAiAssistantFacade for the rules.
/// This file: common parts (switches, daily limit, online model, logging) and the AI usage log.
/// Patient / Doctor / Admin parts are in AiAssistantFacade.Patient.cs, .Doctor.cs and .Admin.cs.
///
/// How an answer is made:
///  1. The rule-based assistant always makes the answer from real data (departments, branches, own appointments ...).
///  2. If the online model is allowed (key in User Secrets + setting On), it rewrites the answer from the SAME facts
///     with strict instructions. If it fails, step 1's answer is used. Emergency answers never go to the online model.
///  3. One AIInteractionLog row is written (masked question, provider, answer, approval status).
/// </summary>
public partial class AiAssistantFacade : IAiAssistantFacade
{
    private readonly IAIInteractionLogRepository _repository;
    private readonly ISystemSettingFacade _settings;
    private readonly IDoctorDirectoryFacade _directory;
    private readonly IBranchFacade _branches;
    private readonly IAppointmentFacade _appointments;
    private readonly IPrescriptionFacade _prescriptions;
    private readonly IConsultationFacade _consultations;
    private readonly IReportFacade _reports;
    private readonly IBranchWorkingHourFacade _branchHours;      // Task 28
    private readonly IBranchHolidayFacade _branchHolidays;       // Task 28
    private readonly IAiTextProvider _provider;
    private readonly ILogger<AiAssistantFacade> _logger;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public AiAssistantFacade(
        IAIInteractionLogRepository repository,
        ISystemSettingFacade settings,
        IDoctorDirectoryFacade directory,
        IBranchFacade branches,
        IAppointmentFacade appointments,
        IPrescriptionFacade prescriptions,
        IConsultationFacade consultations,
        IReportFacade reports,
        IBranchWorkingHourFacade branchHours,
        IBranchHolidayFacade branchHolidays,
        IAiTextProvider provider,
        ILogger<AiAssistantFacade> logger)
    {
        _repository = repository;
        _settings = settings;
        _directory = directory;
        _branches = branches;
        _appointments = appointments;
        _prescriptions = prescriptions;
        _consultations = consultations;
        _reports = reports;
        _branchHours = branchHours;
        _branchHolidays = branchHolidays;
        _provider = provider;
        _logger = logger;
    }

    // ---------------- Switches and daily limit ----------------

    public async Task<AiStatus> GetStatusAsync(string audience, string userId)
    {
        var status = new AiStatus
        {
            DailyLimit = await _settings.GetIntAsync(SettingKeys.AiDailyLimitPerUser),
            UsedToday = await _repository.CountSinceAsync(userId, DateTime.Today),
            Provider = await UseOnlineModelAsync() ? _provider.Name : AiRules.ProviderRuleBased
        };

        if (!await _settings.GetBoolAsync(SettingKeys.AiEnabled))
        {
            status.OffMessage = "The AI Assistant is turned off by the hospital.";
            return status;
        }

        var key = audience switch
        {
            AiAudience.Patient => SettingKeys.AiPatientEnabled,
            AiAudience.Doctor => SettingKeys.AiDoctorEnabled,
            _ => SettingKeys.AiAdminEnabled
        };

        if (!await _settings.GetBoolAsync(key))
        {
            status.OffMessage = "This part of the AI Assistant is turned off by the hospital.";
            return status;
        }

        status.Enabled = true;
        return status;
    }

    // Null = the user can make a request now. Otherwise the message to show.
    private async Task<string?> CheckCanUseAsync(string audience, string userId)
    {
        var status = await GetStatusAsync(audience, userId);

        if (!status.Enabled) return status.OffMessage;

        if (status.LeftToday <= 0)
        {
            return $"You have used all {status.DailyLimit} AI requests for today. Please try again tomorrow.";
        }

        return null;
    }

    private async Task<bool> UseOnlineModelAsync()
        => _provider.IsConfigured && await _settings.GetBoolAsync(SettingKeys.AiUseExternalProvider);

    // Asks the online model when it is allowed. Returns null when it is not used or fails (use the rule-based text).
    private async Task<AiProviderResult?> TryOnlineAsync(string systemPrompt, string userText, bool alreadyMasked = false)
    {
        if (!await UseOnlineModelAsync()) return null;

        var result = await _provider.CompleteAsync(systemPrompt, alreadyMasked ? userText : AiRules.Mask(userText));

        if (!result.Success)
        {
            _logger.LogInformation("Online AI not used: {Error}", result.Error);
            return null;
        }

        return result;
    }

    // ---------------- ApprovalStatus values (database CHECK constraint) ----------------
    // The MediCareDB table has a CHECK constraint on AIInteractionLog.ApprovalStatus (CK_AIInteractionLog_Approval).
    // Its allowed values are read once from SQL Server, and our statuses are saved as the closest allowed value.
    // Only DoctorNoteDraft rows really need approval; every other row is "answer only" (decided by Purpose, not by status).

    private static List<string>? _allowedStatuses;
    private static bool _allowedLoaded;
    private static readonly SemaphoreSlim AllowedLock = new(1, 1);

    private static readonly Dictionary<string, string[]> StatusCandidates = new()
    {
        [AiApprovalStatus.NotRequired] = new[] { AiApprovalStatus.NotRequired, "NotApplicable", "N/A", "NA", "None", "AutoApproved", "Auto", "Completed", "Approved" },
        [AiApprovalStatus.Pending] = new[] { AiApprovalStatus.Pending, "Draft", "PendingReview", "PendingApproval", "AwaitingApproval", "Review" },
        [AiApprovalStatus.Approved] = new[] { AiApprovalStatus.Approved, "Accepted", "Final" },
        [AiApprovalStatus.Edited] = new[] { AiApprovalStatus.Edited, "Edited", "Modified", "Approved", "Accepted", "Final" },
        [AiApprovalStatus.Rejected] = new[] { AiApprovalStatus.Rejected, "Discarded", "Declined" }
    };

    // Used when the constraint cannot be read: the most common values.
    private static readonly Dictionary<string, string> StatusFallback = new()
    {
        [AiApprovalStatus.NotRequired] = AiApprovalStatus.Approved,
        [AiApprovalStatus.Pending] = AiApprovalStatus.Pending,
        [AiApprovalStatus.Approved] = AiApprovalStatus.Approved,
        [AiApprovalStatus.Edited] = AiApprovalStatus.Approved,
        [AiApprovalStatus.Rejected] = AiApprovalStatus.Rejected
    };

    private async Task<List<string>?> AllowedStatusesAsync()
    {
        if (_allowedLoaded) return _allowedStatuses;

        await AllowedLock.WaitAsync();
        try
        {
            if (!_allowedLoaded)
            {
                _allowedStatuses = await _repository.GetAllowedApprovalStatusesAsync();
                _allowedLoaded = true;
                _logger.LogInformation("AIInteractionLog.ApprovalStatus allowed values: {Values}",
                    _allowedStatuses is null ? "(not readable, defaults used)" : string.Join(", ", _allowedStatuses));
            }
        }
        finally
        {
            AllowedLock.Release();
        }

        return _allowedStatuses;
    }

    // Our status -> the value saved in the database.
    private async Task<string> StoredStatusAsync(string status)
    {
        var allowed = await AllowedStatusesAsync();
        var fallback = StatusFallback.TryGetValue(status, out var f) ? f : status;

        if (allowed is null) return fallback;

        foreach (var candidate in StatusCandidates.TryGetValue(status, out var c) ? c : new[] { status })
        {
            var match = allowed.FirstOrDefault(a => a.Equals(candidate, StringComparison.OrdinalIgnoreCase));
            if (match is not null) return match;
        }

        return allowed.FirstOrDefault(a => a.Equals(fallback, StringComparison.OrdinalIgnoreCase)) ?? allowed[0];
    }

    // Value saved in the database -> our status (for screens and checks).
    private static string LogicalStatus(AIInteractionLog log)
    {
        if (log.Purpose != AiPurpose.DoctorNoteDraft) return AiApprovalStatus.NotRequired;

        var stored = log.ApprovalStatus ?? "";
        bool Is(string status) => StatusCandidates[status].Any(c => c.Equals(stored, StringComparison.OrdinalIgnoreCase));

        if (Is(AiApprovalStatus.Pending)) return AiApprovalStatus.Pending;
        if (Is(AiApprovalStatus.Rejected)) return AiApprovalStatus.Rejected;
        if (stored.Equals(AiApprovalStatus.Edited, StringComparison.OrdinalIgnoreCase)
            || ReadInput(log.InputSummary).Note == EditedNote) return AiApprovalStatus.Edited;
        return AiApprovalStatus.Approved;
    }

    private const string EditedNote = "edited by doctor";

    // ---------------- Logging (FR-75) ----------------

    private async Task<AIInteractionLog> LogAsync(string? userId, string role, string purpose, string input, string provider,
                                                  string output, string status, long? consultationId = null, string? note = null)
    {
        var log = new AIInteractionLog
        {
            UserId = userId,
            UserRole = AiRules.Cut(role, 100),
            Purpose = AiRules.Cut(purpose, 100),
            ConsultationId = consultationId,
            InputSummary = JsonSerializer.Serialize(new AiInputSummary
            {
                Q = AiRules.Cut(AiRules.Mask(input), AiRules.MaxInputSummaryLength),
                Provider = provider,
                Note = note
            }, Json),
            OutputContent = output,
            ApprovalStatus = await StoredStatusAsync(status),
            CreatedAt = DateTime.Now
        };

        _repository.Add(log);
        await _repository.SaveAsync();
        return log;
    }

    private static AiInputSummary ReadInput(string? inputSummary)
    {
        if (string.IsNullOrWhiteSpace(inputSummary)) return new AiInputSummary();

        try
        {
            return JsonSerializer.Deserialize<AiInputSummary>(inputSummary) ?? new AiInputSummary { Q = inputSummary };
        }
        catch (JsonException)
        {
            // Row written by hand / older format.
            return new AiInputSummary { Q = inputSummary, Provider = "" };
        }
    }

    private static AiReply ToReply(AIInteractionLog log)
    {
        var input = ReadInput(log.InputSummary);

        return new AiReply
        {
            Success = true,
            LogId = log.AIInteractionLogId,
            Purpose = log.Purpose,
            Question = input.Q,
            Answer = log.OutputContent ?? "",
            Provider = input.Provider,
            IsEmergency = log.Purpose is AiPurpose.PatientEmergency or AiPurpose.ChatBoxEmergency,
            CreatedAt = log.CreatedAt
        };
    }

    public async Task<List<AiReply>> GetTodayChatAsync(string userId, string audience)
    {
        var purposes = audience switch
        {
            AiAudience.Patient => new[] { AiPurpose.PatientFaq, AiPurpose.PatientSymptomGuide, AiPurpose.PatientEmergency, AiPurpose.PatientMyInfo },
            AiAudience.Doctor => new[] { AiPurpose.DoctorHistorySummary },
            _ => new[] { AiPurpose.AdminDataQuestion }
        };

        var logs = await _repository.GetRecentAsync(userId, purposes, DateTime.Today, AiRules.ChatHistoryRows);
        return logs.OrderBy(l => l.AIInteractionLogId).Select(ToReply).ToList();
    }

    // ---------------- AI usage log ----------------

    public async Task<AiLogPage> SearchLogAsync(AiLogFilter filter)
    {
        var to = (filter.To ?? DateTime.Today).Date;
        var from = (filter.From ?? to.AddDays(-6)).Date;
        if (from > to) (from, to) = (to, from);
        if ((to - from).TotalDays > 366) from = to.AddDays(-366);

        filter.From = from;
        filter.To = to;
        filter.Page = Math.Max(1, filter.Page);

        var query = new AiLogQuery
        {
            From = from,
            To = to,
            Purpose = AiPurpose.All.Contains(filter.Purpose) ? filter.Purpose : null,
            Status = null,
            Role = string.IsNullOrWhiteSpace(filter.Role) ? null : filter.Role.Trim(),
            User = string.IsNullOrWhiteSpace(filter.User) ? null : filter.User.Trim(),
            Skip = (filter.Page - 1) * AiRules.LogPageSize,
            Take = AiRules.LogPageSize
        };

        // Status filter = doctor drafts in that state (other rows are answers only).
        if (filter.Status is AiApprovalStatus.Pending or AiApprovalStatus.Approved or AiApprovalStatus.Rejected)
        {
            query.Purpose = AiPurpose.DoctorNoteDraft;
            query.Status = await StoredStatusAsync(filter.Status);
        }
        else
        {
            filter.Status = null;
        }

        var (rows, total) = await _repository.SearchAsync(query);

        return new AiLogPage
        {
            Filter = filter,
            Items = rows.Select(ToItem).ToList(),
            Total = total,
            PageCount = Math.Max(1, (int)Math.Ceiling(total / (double)AiRules.LogPageSize)),
            ByPurpose = (await _repository.CountByAsync(query, "Purpose")).ToDictionary(r => r.Key, r => r.Count),
            ByStatus = (await _repository.CountByAsync(query, "Status"))
                .GroupBy(r => LogicalStatus(new AIInteractionLog { Purpose = AiPurpose.DoctorNoteDraft, ApprovalStatus = r.Key }))
                .ToDictionary(g => g.Key, g => g.Sum(r => r.Count))
        };
    }

    public async Task<AiLogItem?> GetLogAsync(long logId)
    {
        var row = await _repository.GetRowAsync(logId);
        return row is null ? null : ToItem(row);
    }

    private static AiLogItem ToItem(AiLogRow row)
    {
        var input = ReadInput(row.Log.InputSummary);

        return new AiLogItem
        {
            LogId = row.Log.AIInteractionLogId,
            CreatedAt = row.Log.CreatedAt,
            UserName = row.UserName,
            UserEmail = row.UserEmail,
            UserRole = row.Log.UserRole,
            Purpose = row.Log.Purpose,
            Status = LogicalStatus(row.Log),
            Provider = input.Provider,
            Question = input.Q,
            Output = row.Log.OutputContent,
            ConsultationId = row.Log.ConsultationId,
            ApprovedByName = row.ApprovedByName
        };
    }
}
