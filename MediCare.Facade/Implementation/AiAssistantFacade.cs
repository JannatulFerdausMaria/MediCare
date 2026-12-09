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
    private async Task<AiProviderResult?> TryOnlineAsync(string systemPrompt, string userText)
    {
        if (!await UseOnlineModelAsync()) return null;

        var result = await _provider.CompleteAsync(systemPrompt, AiRules.Mask(userText));

        if (!result.Success)
        {
            _logger.LogInformation("Online AI not used: {Error}", result.Error);
            return null;
        }

        return result;
    }

    // ---------------- Logging (FR-75) ----------------

    private async Task<AIInteractionLog> LogAsync(string userId, string role, string purpose, string input, string provider,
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
            ApprovalStatus = status,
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
            IsEmergency = log.Purpose == AiPurpose.PatientEmergency,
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
            Status = AiApprovalStatus.All.Contains(filter.Status) ? filter.Status : null,
            Role = string.IsNullOrWhiteSpace(filter.Role) ? null : filter.Role.Trim(),
            User = string.IsNullOrWhiteSpace(filter.User) ? null : filter.User.Trim(),
            Skip = (filter.Page - 1) * AiRules.LogPageSize,
            Take = AiRules.LogPageSize
        };

        var (rows, total) = await _repository.SearchAsync(query);

        return new AiLogPage
        {
            Filter = filter,
            Items = rows.Select(ToItem).ToList(),
            Total = total,
            PageCount = Math.Max(1, (int)Math.Ceiling(total / (double)AiRules.LogPageSize)),
            ByPurpose = (await _repository.CountByAsync(query, "Purpose")).ToDictionary(r => r.Key, r => r.Count),
            ByStatus = (await _repository.CountByAsync(query, "Status")).ToDictionary(r => r.Key, r => r.Count)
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
            Status = row.Log.ApprovalStatus,
            Provider = input.Provider,
            Question = input.Q,
            Output = row.Log.OutputContent,
            ConsultationId = row.Log.ConsultationId,
            ApprovedByName = row.ApprovedByName
        };
    }
}
