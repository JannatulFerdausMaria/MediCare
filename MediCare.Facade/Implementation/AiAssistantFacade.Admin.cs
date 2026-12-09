using System.Globalization;
using System.Text;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Admin / Branch Manager data questions (FR-71 to FR-73).
/// Numbers come ONLY from the Reports module with the user's report scope (a Branch Manager sees only their branches).
/// No free SQL is ever made from the question.
/// </summary>
public partial class AiAssistantFacade
{
    private const string DataSystemPrompt =
        "You are the MediCare hospital data assistant for managers. Answer the QUESTION in at most 120 words using ONLY the FACTS " +
        "(numbers from the hospital reports). Never invent or estimate a number that is not in the facts; if the facts do not " +
        "answer the question, say which report screen to open. Money is in Taka (Tk). Plain text, short lines.";

    public async Task<AiReply> AskDataAsync(string userId, bool isAdmin, string? question)
    {
        var block = await CheckCanUseAsync(AiAudience.Admin, userId);
        if (block is not null) return AiReply.Fail(block);

        var text = (question ?? "").Trim();
        if (text.Length < 2) return AiReply.Fail("Please type your question.");
        if (text.Length > AiRules.MaxQuestionLength) return AiReply.Fail($"Please keep the question under {AiRules.MaxQuestionLength} characters.");

        var scope = await _reports.GetScopeAsync(userId, isAdmin);
        var role = isAdmin ? AiAudience.Admin : AiAudience.BranchManager;

        if (!scope.HasAnyBranch)
        {
            return AiReply.Fail("No branch is given to you yet, so there is no data to answer from. Ask the System Administrator.");
        }

        var (from, to, periodLabel) = ReadPeriod(text);

        // A branch named in the question (only one the user can see).
        var branches = (await _reports.GetAllBranchesAsync()).Where(b => scope.CanSee(b.BranchId)).ToList();
        var branch = branches.FirstOrDefault(b => AiText.HasWord(text, b.BranchName) || AiText.HasWord(text, b.BranchCode));

        var filter = _reports.Normalize(new ReportFilter { From = from, To = to, BranchId = branch?.BranchId }, scope);
        var dash = await _reports.GetDashboardAsync(filter, scope);
        var t = dash.Total;

        var where = branch is null ? (scope.AllBranches ? "all branches" : "your branches") : branch.BranchName;
        var facts = new StringBuilder();
        facts.AppendLine($"Period: {periodLabel} ({filter.From:dd MMM yyyy} to {filter.To:dd MMM yyyy}), {where}.");

        var any = false;

        if (AiText.HasAny(text, "appointment", "booking", "visit", "patient", "how many", "completed", "cancel", "upcoming"))
        {
            facts.AppendLine($"Appointments: {t.Appointments} (completed {t.Completed}, cancelled {t.Cancelled}, upcoming {t.Upcoming}, missed {t.Missed}).");
            any = true;
        }

        if (AiText.HasAny(text, "no-show", "no show", "noshow", "missed", "absent"))
        {
            facts.AppendLine($"No-show rate: {t.NoShowRate:0.#}% ({t.Missed} missed of {t.Completed + t.Missed} visits that should have happened).");
            any = true;
        }

        if (AiText.HasAny(text, "revenue", "income", "earn", "sale", "money", "collect", "payment", "refund", "outstanding", "due", "discount", "taka"))
        {
            facts.AppendLine($"Revenue (finalized invoices): Tk {Money(t.Revenue)}; discount Tk {Money(t.Discount)}; " +
                             $"collected Tk {Money(t.Collected)}; refunded Tk {Money(t.Refunded)}; net collected Tk {Money(t.NetCollected)}; " +
                             $"outstanding (unpaid) Tk {Money(t.Outstanding)} in {dash.OutstandingInvoices} invoice(s).");
            any = true;
        }

        if (AiText.HasAny(text, "department"))
        {
            facts.AppendLine("Departments by appointments: " + TopRows(dash.ByDepartment));
            any = true;
        }

        if (AiText.HasAny(text, "doctor"))
        {
            facts.AppendLine("Doctors by appointments: " + TopRows(dash.ByDoctor));
            any = true;
        }

        if (AiText.HasAny(text, "branch", "compare"))
        {
            facts.AppendLine("Branches: " + (dash.ByBranch.Count == 0 ? "no data" : string.Join("; ",
                dash.ByBranch.OrderByDescending(b => b.Appointments)
                    .Select(b => $"{b.Name}: {b.Appointments} appointments, revenue Tk {Money(b.Revenue)}, no-show {b.NoShowRate:0.#}%"))) + ".");
            any = true;
        }

        if (AiText.HasAny(text, "busy", "peak", "rush", "hour", "busiest"))
        {
            facts.AppendLine("Busiest hours: " + TopNamed(dash.BusyHours) + ". Busiest days: " + TopNamed(dash.BusyDays) + ".");
            any = true;
        }

        if (AiText.HasAny(text, "feedback", "rating", "satisf", "review", "star"))
        {
            facts.AppendLine(t.FeedbackCount == 0
                ? "Feedback: none in this period."
                : $"Feedback: {t.FeedbackCount} review(s), average rating {t.AverageRating:0.#} of 5.");
            any = true;
        }

        if (!any)
        {
            // Overview when the question matched nothing.
            facts.AppendLine($"Appointments: {t.Appointments} (completed {t.Completed}, cancelled {t.Cancelled}, upcoming {t.Upcoming}).");
            facts.AppendLine($"No-show rate: {t.NoShowRate:0.#}%.");
            facts.AppendLine($"Revenue Tk {Money(t.Revenue)}, net collected Tk {Money(t.NetCollected)}, outstanding Tk {Money(t.Outstanding)}.");
            facts.AppendLine(t.FeedbackCount == 0 ? "Feedback: none." : $"Average rating {t.AverageRating:0.#} of 5 ({t.FeedbackCount} reviews).");
            facts.AppendLine("You can ask about: appointments, no-show, revenue / collected / outstanding, departments, doctors, branches, busy hours, feedback; " +
                             "and a period: today, yesterday, this week, last week, this month, last month, last 7 / 30 days, this year.");
        }

        facts.Append($"Details: Reports & Analytics (/{UrlRewrite.AdminUrl.Reports}).");

        var rule = facts.ToString();
        var online = await TryOnlineAsync(DataSystemPrompt, $"FACTS:\n{rule}\n\nQUESTION:\n{text}");
        var answer = online?.Text ?? rule;
        var provider = online?.Provider ?? AiRules.ProviderRuleBased;

        var log = await LogAsync(userId, role, AiPurpose.AdminDataQuestion, text, provider, answer, AiApprovalStatus.NotRequired,
            note: $"{periodLabel}; {where}");

        var reply = ToReply(log);
        reply.Links.Add(new AiLink("Open Reports & Analytics", "/" + UrlRewrite.AdminUrl.Reports));
        return reply;
    }

    // "today", "last month" ... -> dates. Default: last 30 days.
    public static (DateTime From, DateTime To, string Label) ReadPeriod(string text)
    {
        var today = DateTime.Today;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var monthStart = new DateTime(today.Year, today.Month, 1);

        if (AiText.HasAny(text, "today", "aaj", "aj ")) return (today, today, "today");
        if (AiText.HasAny(text, "yesterday", "gotokal")) return (today.AddDays(-1), today.AddDays(-1), "yesterday");
        if (AiText.HasAny(text, "last week", "previous week")) return (monday.AddDays(-7), monday.AddDays(-1), "last week");
        if (AiText.HasAny(text, "this week")) return (monday, today, "this week");
        if (AiText.HasAny(text, "last month", "previous month")) return (monthStart.AddMonths(-1), monthStart.AddDays(-1), "last month");
        if (AiText.HasAny(text, "this month")) return (monthStart, today, "this month");
        if (AiText.HasAny(text, "this year")) return (new DateTime(today.Year, 1, 1), today, "this year");
        if (AiText.HasAny(text, "last 7 days", "past 7 days", "last seven days")) return (today.AddDays(-6), today, "last 7 days");

        return (today.AddDays(-29), today, "last 30 days");
    }

    private static string TopRows(List<SummaryRow> rows)
        => rows.Count == 0
            ? "no data"
            : string.Join("; ", rows.OrderByDescending(r => r.Appointments).Take(5)
                .Select(r => $"{r.Name} {r.Appointments} (completed {r.Completed}, revenue Tk {Money(r.Revenue)})")) + ".";

    private static string TopNamed(List<NamedValue> values)
        => values.Count == 0
            ? "no data"
            : string.Join(", ", values.OrderByDescending(v => v.Value).Take(3).Select(v => $"{v.Label} ({v.Value:0})"));

    private static string Money(decimal value) => value.ToString("#,##0.00", CultureInfo.InvariantCulture);
}
