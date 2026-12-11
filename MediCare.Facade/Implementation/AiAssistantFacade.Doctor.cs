using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MediCare.Entities;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Doctor AI (FR-66 to FR-70).
///  - History summary: answer only (NotRequired).
///  - Note draft: Pending. Saved into the consultation's DRAFT notes only when the same doctor approves it (FR-70).
///    The draft never writes Diagnosis or Allergies, and the doctor still finalizes the consultation as before.
/// </summary>
public partial class AiAssistantFacade
{
    private const string DraftSystemPrompt =
        "You are a clinical documentation assistant for doctors at MediCare hospital. " +
        "Rewrite the doctor's ROUGH NOTES into clear, short clinical notes. " +
        "Use ONLY information written in the rough notes and the vitals given; never add symptoms, findings, tests, " +
        "medicines, doses or a diagnosis that are not written. Do not write a diagnosis at all. Keep medical abbreviations the doctor used. " +
        "Reply with JSON only, no other text: " +
        "{\"ChiefComplaint\":\"one line\",\"ClinicalNotes\":\"history and examination, one point per line starting with '- '\"," +
        "\"Plan\":\"advice, tests, follow-up, one point per line starting with '- '\"}. Use \"\" for a part with no information.";

    private const string HistorySystemPrompt =
        "You are a clinical assistant for a doctor at MediCare hospital. Summarize the patient's EARLIER VISITS below for the doctor " +
        "in at most 150 words: repeated problems, diagnoses, allergies, important vitals trends and follow-ups. " +
        "Use ONLY the given facts; never add a new diagnosis or treatment advice. Plain text, short lines starting with '- '.";

    private static readonly string[] ComplaintWords =
        { "c/o", "complain", "complaint", "cc:", "presents with", "presented with", "came with", "comes with", "history of present" };

    private static readonly string[] PlanWords =
        { "plan", "adv", "advice", "advised", "rx", "start ", "continue", "review", "follow", "f/u", "test", "investigation",
          "cbc", "x-ray", "xray", "usg", "ecg", "refer", "rest", "diet", "repeat", "check again", "come back" };

    // ---------------- History summary (FR-66) ----------------

    public async Task<AiReply> SummarizeHistoryAsync(long consultationId, string userId)
    {
        var block = await CheckCanUseAsync(AiAudience.Doctor, userId);
        if (block is not null) return AiReply.Fail(block);

        var details = await _consultations.GetDetailsAsync(consultationId);
        if (details is null) return AiReply.Fail("Consultation not found.");

        var history = await _consultations.GetPatientHistoryAsync(details.Consultation.PatientId);
        var visits = history?.Visits
            .Where(v => v.Consultation.ConsultationId != consultationId)
            .OrderByDescending(v => v.Consultation.StartedAt)
            .Take(AiRules.MaxHistoryVisits)
            .ToList() ?? new();

        var allergies = await _prescriptions.GetKnownAllergiesAsync(details.Consultation.PatientId);

        var facts = new StringBuilder();

        if (visits.Count == 0)
        {
            facts.AppendLine("- No earlier visit in MediCare.");
        }

        foreach (var v in visits)
        {
            string Note(string type) => v.Current.TryGetValue(type, out var n) ? OneLine(n.Content, 160) : "";

            facts.Append($"- {v.Consultation.StartedAt.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}");
            if (v.DepartmentName.Length > 0) facts.Append($" ({v.DepartmentName})");
            var cc = Note(ClinicalNoteType.ChiefComplaint);
            var dx = Note(ClinicalNoteType.Diagnosis);
            var plan = Note(ClinicalNoteType.Plan);
            if (cc.Length > 0) facts.Append($": complaint {cc}");
            if (dx.Length > 0) facts.Append($"; diagnosis {dx}");
            if (plan.Length > 0) facts.Append($"; plan {plan}");
            var vital = v.Vitals.OrderByDescending(x => x.RecordedAt).FirstOrDefault();
            if (vital is not null) facts.Append($"; vitals {VitalsText(vital)}");
            if (v.Consultation.FollowUpDate.HasValue) facts.Append($"; follow-up {v.Consultation.FollowUpDate:dd MMM yyyy}");
            facts.AppendLine(".");
        }

        var allergyText = allergies.Count == 0
            ? "- Known drug allergies: none recorded."
            : "- Known drug allergies: " + string.Join("; ", allergies.Select(a => OneLine(a.Text, 80)));

        var rule = $"Earlier visits (newest first, max {AiRules.MaxHistoryVisits}):\n{facts}{allergyText}";
        var online = await TryOnlineAsync(HistorySystemPrompt, "EARLIER VISITS:\n" + rule);
        var answer = online?.Text ?? rule;
        var provider = online?.Provider ?? AiRules.ProviderRuleBased;

        var log = await LogAsync(userId, AiAudience.Doctor, AiPurpose.DoctorHistorySummary,
            $"History summary for consultation {consultationId} ({visits.Count} earlier visit(s))",
            provider, answer, AiApprovalStatus.NotRequired, consultationId);

        return ToReply(log);
    }

    // ---------------- Note draft (FR-67 to FR-70) ----------------

    public async Task<AiReply> DraftNotesAsync(long consultationId, string? roughText, string userId)
    {
        var block = await CheckCanUseAsync(AiAudience.Doctor, userId);
        if (block is not null) return AiReply.Fail(block);

        var text = (roughText ?? "").Trim();
        if (text.Length < 5) return AiReply.Fail("Please write a few words (complaint, findings, plan) for the AI to draft from.");
        if (text.Length > AiRules.MaxRoughNoteLength) return AiReply.Fail($"Please keep the rough notes under {AiRules.MaxRoughNoteLength} characters.");

        var details = await _consultations.GetDetailsAsync(consultationId);
        if (details is null) return AiReply.Fail("Consultation not found.");
        if (details.Consultation.Status != ConsultationStatus.InProgress)
            return AiReply.Fail("This consultation is finalized. AI drafts are only for consultations in progress.");

        var vital = details.Vitals.OrderByDescending(v => v.RecordedAt).FirstOrDefault();
        var vitalsText = vital is null ? null : VitalsText(vital);

        var sections = RuleDraft(text, vitalsText);
        var provider = AiRules.ProviderRuleBased;

        // The online model gets the rough text and vitals only (no name, no patient number).
        var online = await TryOnlineAsync(DraftSystemPrompt,
            $"ROUGH NOTES:\n{text}\n\nLATEST VITALS: {vitalsText ?? "not recorded"}");

        if (online is not null && ParseDraft(online.Text) is { } parsed)
        {
            sections = parsed;
            provider = online.Provider;
        }

        var log = await LogAsync(userId, AiAudience.Doctor, AiPurpose.DoctorNoteDraft, text, provider,
            JsonSerializer.Serialize(sections, Json), AiApprovalStatus.Pending, consultationId);

        return ToReply(log);
    }

    public async Task<AiNoteDraft?> GetDraftAsync(long logId)
    {
        var row = await _repository.GetRowAsync(logId);
        if (row is null || row.Log.Purpose != AiPurpose.DoctorNoteDraft || row.Log.ConsultationId is null) return null;

        var draft = ToDraft(row.Log);
        draft.ApprovedByName = row.ApprovedByName;
        return draft;
    }

    public async Task<List<AiNoteDraft>> GetDraftsAsync(long consultationId)
        => (await _repository.GetForConsultationAsync(consultationId, AiPurpose.DoctorNoteDraft, null)).Select(ToDraft).ToList();

    public async Task<AiResult> ApproveDraftAsync(long logId, IDictionary<string, string?> sections, string userId, string? ipAddress)
    {
        var log = await _repository.GetForUpdateAsync(logId);

        if (log is null || log.Purpose != AiPurpose.DoctorNoteDraft || log.ConsultationId is null)
            return AiResult.Fail("Draft not found.");
        if (LogicalStatus(log) != AiApprovalStatus.Pending)
            return AiResult.Fail($"This draft is already {AiApprovalStatus.Label(LogicalStatus(log)).ToLowerInvariant()}.");
        if (log.UserId != userId)
            return AiResult.Fail("Only the doctor who made this draft can approve it.");

        // Only the AI note types. Empty = "do not use this part" (the doctor's own note stays as it is).
        var final = AiRules.DraftNoteTypes
            .Select(t => (Type: t, Text: sections.TryGetValue(t, out var v) ? (v ?? "").Trim() : ""))
            .Where(x => x.Text.Length > 0)
            .ToDictionary(x => x.Type, x => (string?)x.Text);

        if (final.Count == 0)
            return AiResult.Fail("All parts are empty. Write at least one part, or press Reject.");

        // Saved through the consultation module: same checks (in progress, length) as the doctor's own Save Draft.
        var saved = await _consultations.SaveDraftAsync(log.ConsultationId.Value, final, (await _consultations.GetDetailsAsync(log.ConsultationId.Value))?.Consultation.FollowUpDate, userId);

        if (!saved.Success) return AiResult.Fail(saved.Error ?? "Could not save the notes.");

        var now = DateTime.Now;
        await _repository.MarkAiDraftNotesAsync(log.ConsultationId.Value, final.Keys.ToList(), userId, now);

        var original = ReadSections(log.OutputContent);
        var edited = final.Any(p => !original.TryGetValue(p.Key, out var o) || o.Trim() != p.Value)
                     || original.Any(p => p.Value.Trim().Length > 0 && !final.ContainsKey(p.Key));

        log.ApprovalStatus = await StoredStatusAsync(edited ? AiApprovalStatus.Edited : AiApprovalStatus.Approved);

        if (edited)
        {
            // Kept with the row, because the database may not allow a separate "edited" status.
            var input = ReadInput(log.InputSummary);
            input.Note = EditedNote;
            log.InputSummary = JsonSerializer.Serialize(input, Json);
        }
        log.ApprovedByUserId = userId;

        _repository.Add(new AuditLog
        {
            UserId = userId,
            Action = AiAuditAction.DraftApproved,
            EntityName = nameof(AIInteractionLog),
            EntityId = log.AIInteractionLogId.ToString(CultureInfo.InvariantCulture),
            OldValues = log.OutputContent,   // what the AI suggested
            NewValues = JsonSerializer.Serialize(new { log.ConsultationId, Edited = edited, Saved = final }, Json),
            IPAddress = ipAddress,
            CreatedAt = now
        });

        await SaveConcurrencySafeAsync();

        return AiResult.Ok(edited
            ? "Your edited text is saved in the draft notes. Check them, then Save & Finalize as usual."
            : "AI draft approved and saved in the draft notes. Check them, then Save & Finalize as usual.");
    }

    public async Task<AiResult> RejectDraftAsync(long logId, string? reason, string userId, string? ipAddress)
    {
        var log = await _repository.GetForUpdateAsync(logId);

        if (log is null || log.Purpose != AiPurpose.DoctorNoteDraft) return AiResult.Fail("Draft not found.");
        if (LogicalStatus(log) != AiApprovalStatus.Pending)
            return AiResult.Fail($"This draft is already {AiApprovalStatus.Label(LogicalStatus(log)).ToLowerInvariant()}.");
        if (log.UserId != userId) return AiResult.Fail("Only the doctor who made this draft can reject it.");

        var why = (reason ?? "").Trim();
        if (why.Length == 0) why = "Not useful";
        if (why.Length > AiRules.MaxRejectReasonLength) why = why[..AiRules.MaxRejectReasonLength];

        log.ApprovalStatus = await StoredStatusAsync(AiApprovalStatus.Rejected);
        log.ApprovedByUserId = userId;   // who decided

        _repository.Add(new AuditLog
        {
            UserId = userId,
            Action = AiAuditAction.DraftRejected,
            EntityName = nameof(AIInteractionLog),
            EntityId = log.AIInteractionLogId.ToString(CultureInfo.InvariantCulture),
            NewValues = JsonSerializer.Serialize(new { log.ConsultationId, Reason = why }, Json),
            IPAddress = ipAddress,
            CreatedAt = DateTime.Now
        });

        await SaveConcurrencySafeAsync();
        return AiResult.Ok("AI draft rejected. Nothing was saved in the notes.");
    }

    private async Task SaveConcurrencySafeAsync()
    {
        try
        {
            await _repository.SaveAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not save the AI draft decision.");
            throw;
        }
    }

    // ---------------- Rule-based draft ----------------

    // Splits the rough notes into Chief Complaint / Clinical Notes / Plan by simple words. Adds the latest vitals.
    public static Dictionary<string, string> RuleDraft(string rough, string? vitalsText)
    {
        var pieces = Regex.Split(rough.Replace("\r", ""), @"\n+|;\s*|(?<=[a-z0-9\)])\.\s+(?=[A-Za-z])", RegexOptions.IgnoreCase)
            .Select(p => p.Trim().Trim('-', '*', '•', ' ').Trim())
            .Where(p => p.Length > 0)
            .ToList();

        var complaint = new List<string>();
        var notes = new List<string>();
        var plan = new List<string>();

        foreach (var piece in pieces)
        {
            if (AiText.HasAny(piece, ComplaintWords))
            {
                complaint.Add(StripLabel(piece, ComplaintWords));
            }
            else if (AiText.HasAny(piece, PlanWords))
            {
                plan.Add(StripLabel(piece, new[] { "plan", "adv", "advice", "advised", "rx" }));
            }
            else
            {
                notes.Add(StripLabel(piece, new[] { "o/e", "on examination", "hx", "history", "exam" }, keepWhenNoLabel: true));
            }
        }

        // No complaint words: the first line is usually the complaint.
        if (complaint.Count == 0 && notes.Count > 0)
        {
            complaint.Add(notes[0]);
            notes.RemoveAt(0);
        }

        if (vitalsText is not null && !AiText.HasAny(rough, "bp", "pulse", "temp", "spo2"))
        {
            notes.Add("Vitals: " + vitalsText);
        }

        return new Dictionary<string, string>
        {
            [ClinicalNoteType.ChiefComplaint] = Capital(string.Join("; ", complaint.Where(c => c.Length > 0))),
            [ClinicalNoteType.ClinicalNotes] = string.Join("\n", notes.Where(n => n.Length > 0).Select(n => "- " + Capital(n))),
            [ClinicalNoteType.Plan] = string.Join("\n", plan.Where(p => p.Length > 0).Select(p => "- " + Capital(p)))
        };
    }

    private static string StripLabel(string text, IEnumerable<string> labels, bool keepWhenNoLabel = true)
    {
        foreach (var label in labels)
        {
            var m = Regex.Match(text, @"^\s*" + Regex.Escape(label) + @"\s*[:\-]?\s*", RegexOptions.IgnoreCase);
            if (m.Success && m.Length < text.Length) return text[m.Length..].Trim();
        }

        return keepWhenNoLabel ? text : "";
    }

    private static string Capital(string text)
        => string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];

    // Reads the online model's JSON. Null = not valid (the rule-based draft is used).
    public static Dictionary<string, string>? ParseDraft(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start) return null;

        try
        {
            var raw = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(text[start..(end + 1)]);
            if (raw is null) return null;

            var result = AiRules.DraftNoteTypes.ToDictionary(
                t => t,
                t => raw.TryGetValue(t, out var v) && v.ValueKind == JsonValueKind.String
                    ? AiRules.Cut(v.GetString()!.Trim(), ConsultationRules.MaxNoteLength)
                    : "");

            return result.Values.Any(v => v.Length > 0) ? result : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static Dictionary<string, string> ReadSections(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }

    private static AiNoteDraft ToDraft(AIInteractionLog log)
    {
        var input = ReadInput(log.InputSummary);

        return new AiNoteDraft
        {
            LogId = log.AIInteractionLogId,
            ConsultationId = log.ConsultationId ?? 0,
            UserId = log.UserId,
            Status = LogicalStatus(log),
            Provider = input.Provider,
            RoughText = input.Q,
            Sections = ReadSections(log.OutputContent),
            CreatedAt = log.CreatedAt
        };
    }

    private static string VitalsText(VitalSign v)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(v.BloodPressure)) parts.Add($"BP {v.BloodPressure} mmHg");
        if (v.Pulse.HasValue) parts.Add($"Pulse {v.Pulse:0.#}/min");
        if (v.Temperature.HasValue) parts.Add($"Temp {v.Temperature:0.#} F");
        if (v.SpO2.HasValue) parts.Add($"SpO2 {v.SpO2:0.#}%");
        if (v.Weight.HasValue) parts.Add($"Weight {v.Weight:0.#} kg");
        return parts.Count == 0 ? "not recorded" : string.Join(", ", parts);
    }

    private static string OneLine(string? text, int max)
        => AiRules.Cut(Regex.Replace(text ?? "", @"\s+", " ").Trim(), max);
}
