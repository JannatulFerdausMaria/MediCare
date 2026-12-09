using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>Chat screen (patient Health Assistant / admin data assistant).</summary>
public class AiChatViewModel
{
    public AiStatus Status { get; set; } = new();
    public List<AiReply> Chat { get; set; } = new();

    // The newest answer (with its links), shown right after asking.
    public AiReply? Latest { get; set; }

    public string? Question { get; set; }
    public string? Error { get; set; }

    // Example questions (buttons).
    public List<string> Examples { get; set; } = new();

    public string Disclaimer { get; set; } = string.Empty;
}

/// <summary>Doctor: review one AI draft.</summary>
public class AiDraftReviewViewModel
{
    public AiNoteDraft Draft { get; set; } = null!;
    public string PatientName { get; set; } = string.Empty;
    public DateTime ConsultationDate { get; set; }
    public bool CanDecide { get; set; }

    // The doctor's current draft notes (to compare with the AI text).
    public Dictionary<string, string> CurrentNotes { get; set; } = new();
}

/// <summary>AI card on the consultation screen.</summary>
public class AiConsultationCardViewModel
{
    public long ConsultationId { get; set; }
    public AiStatus Status { get; set; } = new();
    public bool CanDraft { get; set; }
    public List<AiNoteDraft> Drafts { get; set; } = new();
}

/// <summary>Doctor: patient history summary.</summary>
public class AiHistoryViewModel
{
    public long ConsultationId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public AiReply Reply { get; set; } = new();
}
