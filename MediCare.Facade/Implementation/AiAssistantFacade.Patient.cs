using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Patient Health Assistant (FR-61 to FR-65).
/// Never gives a diagnosis, a medicine or a dose. Emergency words -> "call 999 / go to emergency" (never the online model).
/// </summary>
public partial class AiAssistantFacade
{
    private const string PatientSystemPrompt =
        "You are the MediCare hospital help assistant for patients in Bangladesh. " +
        "Rewrite the FACTS below into a short, friendly answer (at most 120 words) to the patient's QUESTION. " +
        "Rules: use ONLY the facts; never invent doctors, departments, times, prices or phone numbers; " +
        "never give a diagnosis, a medicine name, a dose or a treatment; never say the patient does not need a doctor; " +
        "if the question asks for a diagnosis or medicine, say a doctor must decide. " +
        "Keep every URL from the facts exactly as written. Answer in the same language as the question " +
        "(English, Bangla or Banglish). Plain text, no markdown headings.";

    private static readonly string[] MedicineAdviceWords =
    {
        "which medicine", "what medicine", "which tablet", "what tablet", "should i take", "can i take", "what dose", "how much dose",
        "antibiotic for", "medicine for", "ki oshud", "kon oshud", "oshudh khabo", "oshud khabo"
    };

    private static readonly string[] MyInfoWords =
    {
        "my appointment", "my next appointment", "my booking", "my bookings", "my visit", "my prescription", "my medicine",
        "my medicines", "my tablet", "how to take my", "when is my", "amar appointment", "amar oshud", "amar prescription"
    };

    private static readonly string[] SymptomWords =
    {
        "pain", "ache", "problem", "suffering", "symptom", "hurt", "sick", "ill", "betha", "which doctor", "which department",
        "kon doctor", "kon department", "specialist", "swelling", "bleeding", "infection"
    };

    public async Task<AiReply> AskPatientAsync(string userId, int? patientId, string? question)
    {
        var block = await CheckCanUseAsync(AiAudience.Patient, userId);
        if (block is not null) return AiReply.Fail(block);

        var text = (question ?? "").Trim();

        if (text.Length < 2) return AiReply.Fail("Please type your question.");
        if (text.Length > AiRules.MaxQuestionLength) return AiReply.Fail($"Please keep the question under {AiRules.MaxQuestionLength} characters.");

        // 1. Safety first: self-harm / emergency words. Fixed answer, never sent to the online model.
        if (AiRedFlags.IsSelfHarm(text))
        {
            var answer =
                "I am really sorry you are feeling this way. You are not alone, and help is available right now. " +
                $"Please call {AiRules.EmergencyNumber} or go to the nearest emergency department now, " +
                "and tell someone you trust (family or a friend) how you feel. " +
                "If you can, stay with someone until you get help. Our doctors can also see you: talk to our reception.";
            return await PatientReplyAsync(userId, text, AiPurpose.PatientEmergency, answer, AiRules.ProviderRuleBased, true, new(), "self-harm words");
        }

        if (AiRedFlags.IsEmergency(text))
        {
            var sb = new StringBuilder();
            sb.AppendLine("What you describe can be an EMERGENCY.");
            sb.AppendLine($"Please call {AiRules.EmergencyNumber} now or go to the nearest emergency department. Do not wait for an online appointment.");
            var branchLines = await BranchLinesAsync(3);
            if (branchLines.Count > 0)
            {
                sb.AppendLine("Our hospitals:");
                foreach (var line in branchLines) sb.AppendLine(line);
            }
            return await PatientReplyAsync(userId, text, AiPurpose.PatientEmergency, sb.ToString().Trim(), AiRules.ProviderRuleBased, true, new(), "emergency words");
        }

        // 2. Rule-based answer from real data.
        string purpose;
        string rule;
        var links = new List<AiLink>();

        if (AiText.HasAny(text, MedicineAdviceWords))
        {
            purpose = AiPurpose.PatientSymptomGuide;
            var (deptText, deptLinks) = await SuggestDepartmentsAsync(text);
            rule = "I cannot suggest a medicine or a dose. Only a doctor who examines you can decide that. " +
                   "Please do not start, stop or change a medicine on your own.\n" + deptText;
            links.AddRange(deptLinks);
        }
        else if (AiText.HasAny(text, MyInfoWords))
        {
            purpose = AiPurpose.PatientMyInfo;
            rule = patientId is null
                ? "I could not find your patient record. Please contact reception."
                : await MyInfoAsync(patientId.Value, text, links);
        }
        else if (AiSymptomMap.Rules.Any(r => AiText.HasAny(text, r.Words)))
        {
            // A known symptom: department suggestion (the links also lead to booking).
            purpose = AiPurpose.PatientSymptomGuide;
            var (deptText, deptLinks) = await SuggestDepartmentsAsync(text);
            rule = deptText;
            links.AddRange(deptLinks);
        }
        else if (await FaqAsync(text, links) is { } faq)
        {
            purpose = AiPurpose.PatientFaq;
            rule = faq;
        }
        else if (AiText.HasAny(text, SymptomWords))
        {
            purpose = AiPurpose.PatientSymptomGuide;
            var (deptText, deptLinks) = await SuggestDepartmentsAsync(text);
            rule = deptText;
            links.AddRange(deptLinks);
        }
        else
        {
            purpose = AiPurpose.PatientFaq;
            rule = "I can help you with:\n" +
                   "- which department to visit for a health problem (for example: \"I have skin rash\")\n" +
                   "- how to book, cancel or reschedule an appointment\n" +
                   "- your next appointment and how to take your prescribed medicines\n" +
                   "- bills and payments, our branches, addresses and phone numbers.\n" +
                   "Please ask one of these.";
        }

        // 3. Online model (optional) rewrites the same facts.
        var online = await TryOnlineAsync(PatientSystemPrompt, $"FACTS:\n{rule}\n\nQUESTION:\n{text}");

        return await PatientReplyAsync(userId, text, purpose, online?.Text ?? rule, online?.Provider ?? AiRules.ProviderRuleBased, false, links, null);
    }

    private async Task<AiReply> PatientReplyAsync(string userId, string question, string purpose, string answer, string provider,
                                                  bool emergency, List<AiLink> links, string? note)
    {
        var log = await LogAsync(userId, AiAudience.Patient, purpose, question, provider, answer, AiApprovalStatus.NotRequired, null, note);
        var reply = ToReply(log);
        reply.IsEmergency = emergency;
        reply.Links = links;
        return reply;
    }

    // ---------------- Department suggestion (FR-62) ----------------

    private async Task<(string Text, List<AiLink> Links)> SuggestDepartmentsAsync(string text)
    {
        var departments = (await _directory.GetDepartmentsAsync()).Where(d => d.DoctorCount > 0).ToList();
        var matched = AiSymptomMap.Rules.Where(r => AiText.HasAny(text, r.Words)).ToList();

        var hints = matched.SelectMany(r => r.DepartmentHints).ToList();
        var found = departments.Where(d => hints.Any(h => AiText.HasWord(d.DepartmentName, h))).ToList();

        if (found.Count == 0)
        {
            found = departments.Where(d => AiSymptomMap.GeneralHints.Any(h => AiText.HasWord(d.DepartmentName, h))).ToList();
        }

        var links = new List<AiLink>();
        var sb = new StringBuilder();

        if (found.Count == 0)
        {
            if (departments.Count == 0)
            {
                return ("Please contact our reception; they will tell you which doctor to see.", links);
            }

            sb.AppendLine("I could not match your problem to one department. These departments have doctors now:");
            found = departments.Take(6).ToList();
        }
        else
        {
            var topics = matched.Count > 0 ? string.Join(", ", matched.Select(m => m.Topic).Distinct()) : "general health";
            sb.AppendLine($"For problems like this ({topics}) you can see a doctor in:");
        }

        foreach (var d in found.Take(4))
        {
            var url = $"/{UrlRewrite.PublicUrl.Doctors}?DepartmentId={d.DepartmentId}";
            sb.AppendLine($"- {d.DepartmentName} ({d.DoctorCount} doctor{(d.DoctorCount == 1 ? "" : "s")}): {url}");
            links.Add(new AiLink($"See {d.DepartmentName} doctors", url));
        }

        sb.Append("This is only a suggestion of where to start, not a diagnosis. The doctor will check you and decide.");
        return (sb.ToString(), links);
    }

    // ---------------- FAQ (FR-61) ----------------

    private async Task<string?> FaqAsync(string text, List<AiLink> links)
    {
        if (AiText.HasAny(text, "cancel", "reschedule", "change my appointment", "change appointment", "move my appointment", "batil"))
        {
            var hours = await _settings.GetIntAsync(SettingKeys.AppointmentPatientCancelHours);
            links.Add(new AiLink("My Appointments", "/" + UrlRewrite.PatientUrl.Appointments));
            return "Open My Appointments (/" + UrlRewrite.PatientUrl.Appointments + "), choose the appointment and press Cancel or Reschedule. " +
                   (hours > 0
                       ? $"Online you can do this until {hours} hour(s) before the appointment; after that please call reception."
                       : "You can do this online until the appointment time.");
        }

        if (AiText.HasAny(text, "book", "appointment", "serial", "make an appointment", "see a doctor", "dekhate chai"))
        {
            var online = await _settings.GetBoolAsync(SettingKeys.AppointmentOnlineBookingEnabled);
            var hold = await _settings.GetIntAsync(SettingKeys.AppointmentHoldMinutes);
            var days = await _settings.GetIntAsync(SettingKeys.AppointmentMaxBookingDaysAhead);
            links.Add(new AiLink("Find a doctor", "/" + UrlRewrite.PublicUrl.Doctors));

            return online
                ? $"To book: open Find a Doctor (/{UrlRewrite.PublicUrl.Doctors}), choose a department, a doctor and a free time. " +
                  $"The time is held for you for {hold} minutes; confirm it in My Appointments. You can book up to {days} days ahead."
                : "Online booking is turned off right now. Please call or visit our reception to book an appointment.";
        }

        if (AiText.HasAny(text, "pay", "payment", "bill", "invoice", "fee", "cost", "price", "taka", "bkash", "card"))
        {
            links.Add(new AiLink("My Invoices", "/" + UrlRewrite.PatientUrl.Invoices));
            return $"Your bills are in My Invoices (/{UrlRewrite.PatientUrl.Invoices}). You can pay online there or at the reception " +
                   "(cash or card), and print or save the invoice as PDF. The doctor's fee is shown when you book.";
        }

        if (AiText.HasAny(text, "branch", "address", "location", "where", "contact", "phone number", "call you", "open", "hours", "kothay", "thikana"))
        {
            var lines = await BranchLinesAsync(5);
            return lines.Count == 0
                ? "Please contact our reception for addresses and opening hours."
                : "Our hospitals:\n" + string.Join("\n", lines);
        }

        if (AiText.HasAny(text, "token", "queue", "waiting", "check in", "check-in"))
        {
            return "When you arrive, go to reception: they check you in and give you a token number. " +
                   "Watch the waiting-room display; your number is called when the doctor is ready.";
        }

        if (AiText.HasAny(text, "feedback", "complain about", "review", "rating"))
        {
            links.Add(new AiLink("Give feedback", "/" + UrlRewrite.PatientUrl.Feedback));
            return $"After a completed visit you can give feedback in /{UrlRewrite.PatientUrl.Feedback}. Thank you, it helps us improve.";
        }

        if (AiText.HasAny(text, "password", "login", "log in", "locked", "register", "account"))
        {
            return "Use Login with your e-mail and password. After 5 wrong tries the account is locked for 15 minutes. " +
                   "If you still cannot log in, please contact reception.";
        }

        return null;
    }

    private async Task<List<string>> BranchLinesAsync(int take)
        => (await _branches.GetAllAsync())
            .Where(b => b.IsActive)
            .OrderBy(b => b.BranchName)
            .Take(take)
            .Select(b => $"- {b.BranchName}: {b.AddressLine}, {b.City}. Phone {b.Phone}")
            .ToList();

    // ---------------- Own appointments / prescriptions (FR-64) ----------------

    private async Task<string> MyInfoAsync(int patientId, string text, List<AiLink> links)
    {
        var sb = new StringBuilder();
        var wantsMedicine = AiText.HasAny(text, "prescription", "medicine", "tablet", "how to take", "oshud");

        if (!wantsMedicine)
        {
            var upcoming = (await _appointments.SearchAsync(patientId, null, null, null))
                .Where(a => (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed)
                            && a.ScheduleSlot != null && a.ScheduleSlot.SlotDate.Date.Add(a.ScheduleSlot.EndTime) >= DateTime.Now)
                .OrderBy(a => a.ScheduleSlot.SlotDate).ThenBy(a => a.ScheduleSlot.StartTime)
                .Take(3)
                .ToList();

            links.Add(new AiLink("My Appointments", "/" + UrlRewrite.PatientUrl.Appointments));

            if (upcoming.Count == 0)
            {
                return $"You have no upcoming appointment. You can book one at /{UrlRewrite.PublicUrl.Doctors}.";
            }

            sb.AppendLine("Your upcoming appointment(s):");
            foreach (var a in upcoming)
            {
                var dbd = a.ScheduleSlot.DoctorBranchDepartment;
                var when = a.ScheduleSlot.SlotDate.ToString("ddd, dd MMM yyyy", CultureInfo.InvariantCulture) + " at " +
                           DateTime.Today.Add(a.ScheduleSlot.StartTime).ToString("hh:mm tt", CultureInfo.InvariantCulture);
                sb.AppendLine($"- {when} with {dbd?.Doctor?.FullName ?? "the doctor"}" +
                              $" ({dbd?.BranchDepartment?.Department?.DepartmentName}, {dbd?.BranchDepartment?.Branch?.BranchName})." +
                              $" Status: {a.Status}{(a.Status == AppointmentStatus.Pending ? " - please confirm it in My Appointments" : "")}.");
            }

            sb.Append("Please come 15 minutes early and check in at reception.");
            return sb.ToString();
        }

        var latest = (await _prescriptions.GetForPatientAsync(patientId, true))
            .Where(p => p.Status == PrescriptionStatus.Finalized)
            .OrderByDescending(p => p.FinalizedAt ?? p.IssuedAt)
            .FirstOrDefault();

        links.Add(new AiLink("My Prescriptions", "/" + UrlRewrite.PatientUrl.Prescriptions));

        if (latest is null)
        {
            return "You have no prescription yet. It appears in My Prescriptions after your doctor finalizes it.";
        }

        sb.AppendLine($"Your latest prescription ({latest.PrescriptionNo}, {(latest.FinalizedAt ?? latest.IssuedAt):dd MMM yyyy}" +
                      $"{(latest.Doctor is null ? "" : ", " + latest.Doctor.FullName)}), as your doctor wrote it:");

        foreach (var item in latest.PrescriptionItems)
        {
            var line = $"- {item.MedicineName}{(string.IsNullOrWhiteSpace(item.Strength) ? "" : " " + item.Strength)}: " +
                       $"{item.Dose}, {item.Frequency}{ExplainFrequency(item.Frequency)}, for {item.DurationDays} day(s)";
            if (!string.IsNullOrWhiteSpace(item.Instructions)) line += $". {item.Instructions}";
            sb.AppendLine(line + ".");
        }

        if (!string.IsNullOrWhiteSpace(latest.Notes)) sb.AppendLine("Doctor's advice: " + latest.Notes);
        sb.Append("Please take the medicines exactly as written. Do not stop or change a medicine without asking your doctor. " +
                  "If you feel worse or have side effects, contact your doctor.");
        return sb.ToString();
    }

    // "1+0+1" -> " (morning and night)", "BD" -> " (2 times a day)".
    public static string ExplainFrequency(string? frequency)
    {
        var f = (frequency ?? "").Trim().ToUpperInvariant().Replace(" ", "");
        var m = Regex.Match(f, @"^(\d)\+(\d)\+(\d)(\+(\d))?$");

        if (m.Success)
        {
            var parts = new List<string>();
            if (m.Groups[1].Value != "0") parts.Add("morning");
            if (m.Groups[2].Value != "0") parts.Add("afternoon");
            if (m.Groups[3].Value != "0") parts.Add("night");
            if (m.Groups[5].Success && m.Groups[5].Value != "0") parts.Add("bedtime");
            return parts.Count == 0 ? "" : " (" + string.Join(" and ", parts) + ")";
        }

        return f switch
        {
            "OD" or "QD" => " (once a day)",
            "BD" or "BID" => " (2 times a day)",
            "TDS" or "TID" => " (3 times a day)",
            "QID" or "QDS" => " (4 times a day)",
            "HS" => " (at bedtime)",
            "SOS" or "PRN" => " (only when needed)",
            "STAT" => " (at once)",
            _ => ""
        };
    }
}
