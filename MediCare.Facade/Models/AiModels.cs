using MediCare.Framework;

namespace MediCare.Facade.Models;

/// <summary>
/// Settings of the AI module ("AiAssistant" section). All optional.
/// The API key is read ONLY from User Secrets (Development) or an environment variable (Production):
///   dotnet user-secrets set "AiAssistant:ApiKey" "sk-ant-..."
/// Never put the key in appsettings.json or in code.
/// </summary>
public class AiAssistantOptions
{
    public const string SectionName = "AiAssistant";

    // "Claude" = use the online model when ApiKey is set and the "Use the online AI model" setting is On.
    // "None" (default) = rule-based only.
    public string Provider { get; set; } = "None";

    public string? ApiKey { get; set; }

    // Claude model id. Default: Claude Opus 5.5. "claude-sonnet-5-5" is cheaper.
    public string Model { get; set; } = "claude-opus-5-5";

    public int MaxTokens { get; set; } = 1500;

    public int TimeoutSeconds { get; set; } = 40;

    public bool HasKey => !string.IsNullOrWhiteSpace(ApiKey);

    public bool UsesClaude => Provider.Trim().Equals("Claude", StringComparison.OrdinalIgnoreCase) && HasKey;
}

/// <summary>What the online model returned.</summary>
public class AiProviderResult
{
    public bool Success { get; init; }
    public string Text { get; init; } = string.Empty;
    public string? Error { get; init; }
    public string Provider { get; init; } = string.Empty;

    public static AiProviderResult Ok(string text, string provider) => new() { Success = true, Text = text, Provider = provider };
    public static AiProviderResult Fail(string error, string provider) => new() { Success = false, Error = error, Provider = provider };
}

/// <summary>A link shown under an answer (for example "See Cardiology doctors").</summary>
public record AiLink(string Label, string Url);

/// <summary>One answer of the assistant.</summary>
public class AiReply
{
    public bool Success { get; set; }
    public string? Error { get; set; }

    public long? LogId { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string Provider { get; set; } = AiRules.ProviderRuleBased;
    public bool IsEmergency { get; set; }
    public List<AiLink> Links { get; set; } = new();
    public DateTime CreatedAt { get; set; }

    public static AiReply Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>One question from the chat box (Task 28).</summary>
public class ChatBoxQuestion
{
    public string? Text { get; set; }

    // The questions asked just before, oldest first (only for the online model).
    public List<string> Previous { get; set; } = new();

    public string? UserId { get; set; }   // null = visitor, not logged in
    public string Role { get; set; } = ChatBoxRules.VisitorRole;
}

/// <summary>The assistant's on / off state for one audience, and how many requests are left today.</summary>
public class AiStatus
{
    public bool Enabled { get; set; }
    public string? OffMessage { get; set; }
    public int DailyLimit { get; set; }
    public int UsedToday { get; set; }
    public string Provider { get; set; } = AiRules.ProviderRuleBased;

    public int LeftToday => Math.Max(0, DailyLimit - UsedToday);
}

/// <summary>Doctor AI: a clinical-note draft (Pending until the doctor approves or rejects it).</summary>
public class AiNoteDraft
{
    public long LogId { get; set; }
    public long ConsultationId { get; set; }
    public string? UserId { get; set; }   // the doctor who made the draft (only they can approve / reject)
    public string Status { get; set; } = AiApprovalStatus.Pending;
    public string Provider { get; set; } = AiRules.ProviderRuleBased;
    public string RoughText { get; set; } = string.Empty;

    // NoteType -> suggested text. Only the note types in AiNoteRules.DraftTypes.
    public Dictionary<string, string> Sections { get; set; } = new();

    public DateTime CreatedAt { get; set; }
    public string? ApprovedByName { get; set; }
}

/// <summary>Result of approve / reject.</summary>
public class AiResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public string? Message { get; private set; }

    public static AiResult Ok(string message) => new() { Success = true, Message = message };
    public static AiResult Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>AI usage log screen filter (System Administrator).</summary>
public class AiLogFilter
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? Purpose { get; set; }
    public string? Status { get; set; }
    public string? Role { get; set; }
    public string? User { get; set; }
    public int Page { get; set; } = 1;
}

public class AiLogItem
{
    public long LogId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
    public string UserRole { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string Question { get; set; } = string.Empty;
    public string? Output { get; set; }
    public long? ConsultationId { get; set; }
    public string? ApprovedByName { get; set; }
}

public class AiLogPage
{
    public AiLogFilter Filter { get; set; } = new();
    public List<AiLogItem> Items { get; set; } = new();
    public int Total { get; set; }
    public int PageCount { get; set; }
    public Dictionary<string, int> ByPurpose { get; set; } = new();
    public Dictionary<string, int> ByStatus { get; set; } = new();
}

/// <summary>
/// What is stored in AIInteractionLog.InputSummary (JSON): the masked question / short input, the provider and a note.
/// The full patient record is never stored here.
/// </summary>
public class AiInputSummary
{
    public string Q { get; set; } = string.Empty;
    public string Provider { get; set; } = AiRules.ProviderRuleBased;
    public string? Note { get; set; }
}
