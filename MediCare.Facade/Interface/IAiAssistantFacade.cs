namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Facade.Models;

/// <summary>
/// MediCare AI Assistant (Task 16, FR-61 to FR-75).
///  - Patient Health Assistant: departments for symptoms (never a diagnosis), emergency words, booking / payment help,
///    own appointments and prescriptions in plain words.
///  - Doctor: clinical-note draft that is saved ONLY after the doctor approves it (FR-70), patient history summary.
///  - Admin / Branch Manager: questions about report numbers (branch access same as Reports).
///  - Every request is written to AIInteractionLog (FR-75). Approve / reject also go to AuditLog.
///  - Works without any API key (rule-based). An online model (Claude) is used only when a key is set in
///    User Secrets AND the "Use the online AI model" setting is On.
/// </summary>
public interface IAiAssistantFacade
{
    // On / off (System Settings) and today's usage for this user. audience = AiAudience value.
    Task<AiStatus> GetStatusAsync(string audience, string userId);

    // ---------------- Patient ----------------

    // patientId = the patient record of this login (null = no patient record: own-data questions are refused).
    Task<AiReply> AskPatientAsync(string userId, int? patientId, string? question);

    // Today's questions and answers of this user for one audience, oldest first (chat on the screen).
    Task<List<AiReply>> GetTodayChatAsync(string userId, string audience);

    // ---------------- Doctor ----------------

    // Summary of the patient's earlier visits (answer only, nothing is saved in the record).
    Task<AiReply> SummarizeHistoryAsync(long consultationId, string userId);

    // Makes a Pending draft of Chief Complaint / Clinical Notes / Plan from the doctor's rough text (and vitals).
    Task<AiReply> DraftNotesAsync(long consultationId, string? roughText, string userId);

    Task<AiNoteDraft?> GetDraftAsync(long logId);

    // All drafts of a consultation, newest first.
    Task<List<AiNoteDraft>> GetDraftsAsync(long consultationId);

    // Doctor approves (maybe after editing): the text goes into the consultation's DRAFT notes (IsAiDraft = true).
    // The doctor still finalizes the consultation as before. Only the doctor who made the draft can approve it.
    Task<AiResult> ApproveDraftAsync(long logId, IDictionary<string, string?> sections, string userId, string? ipAddress);

    Task<AiResult> RejectDraftAsync(long logId, string? reason, string userId, string? ipAddress);

    // ---------------- Admin / Branch Manager ----------------

    Task<AiReply> AskDataAsync(string userId, bool isAdmin, string? question);

    // ---------------- Chat box on every page (Task 28) ----------------

    Task<bool> IsChatBoxOnAsync();

    // General questions from visitors, patients and staff. Never private data, never medical advice.
    Task<AiReply> AskChatBoxAsync(ChatBoxQuestion request);

    // ---------------- AI usage log (System Administrator) ----------------

    Task<AiLogPage> SearchLogAsync(AiLogFilter filter);

    Task<AiLogItem?> GetLogAsync(long logId);
}
