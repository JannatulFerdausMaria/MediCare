using System.Globalization;
using System.Text.Json;
using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Reports & Analytics (Task 13). Only reads data, except the export log and the Branch Manager's branches.
/// Money follows BR-29: revenue from finalized invoices, collections from successful payments,
/// refunds / discounts / outstanding shown separately.
/// </summary>
public class ReportFacade : IReportFacade
{
    private const string NoAppointment = "(no appointment)";

    private readonly IReportRepository _repository;

    public ReportFacade(IReportRepository repository)
    {
        _repository = repository;
    }

    // ------------------------------------------------------------------
    // Scope and filter
    // ------------------------------------------------------------------

    public async Task<ReportScope> GetScopeAsync(string userId, bool isAdmin)
    {
        if (isAdmin)
        {
            return new ReportScope { AllBranches = true };
        }

        return new ReportScope { BranchIds = await _repository.GetActiveBranchIdsAsync(userId) };
    }

    public ReportFilter Normalize(ReportFilter? filter, ReportScope scope)
    {
        var today = DateTime.Today;
        var result = new ReportFilter
        {
            From = filter?.From ?? default,
            To = filter?.To ?? default,
            BranchId = filter?.BranchId,
            DepartmentId = filter?.DepartmentId,
            DoctorId = filter?.DoctorId,
            Rating = filter?.Rating,
            Category = string.IsNullOrWhiteSpace(filter?.Category) ? null : filter!.Category!.Trim()
        };

        if (result.To == default) result.To = today;
        if (result.From == default) result.From = result.To.AddDays(-(ReportRules.DefaultDays - 1));

        result.From = result.From.Date;
        result.To = result.To.Date;

        if (result.From > result.To)
        {
            (result.From, result.To) = (result.To, result.From);
        }

        if (result.Days > ReportRules.MaxDays)
        {
            result.From = result.To.AddDays(-(ReportRules.MaxDays - 1));
        }

        // A branch that is not theirs is ignored (never shown).
        if (result.BranchId.HasValue && !scope.CanSee(result.BranchId.Value))
        {
            result.BranchId = null;
        }

        if (result.Rating is < FeedbackRules.MinRating or > FeedbackRules.MaxRating)
        {
            result.Rating = null;
        }

        if (result.Category is not null && !FeedbackCategory.All.Contains(result.Category))
        {
            result.Category = null;
        }

        return result;
    }

    private static ReportQuery ToQuery(ReportFilter filter, ReportScope scope)
    {
        IReadOnlyCollection<int>? branchIds =
            filter.BranchId.HasValue ? new List<int> { filter.BranchId.Value } :
            scope.AllBranches ? null :
            scope.BranchIds;

        return new ReportQuery
        {
            From = filter.From,
            To = filter.To,
            BranchIds = branchIds,
            DepartmentId = filter.DepartmentId,
            DoctorId = filter.DoctorId
        };
    }

    private static IReadOnlyCollection<int>? ScopeIds(ReportScope scope) => scope.AllBranches ? null : scope.BranchIds;

    // ------------------------------------------------------------------
    // Load everything once, then group in memory
    // ------------------------------------------------------------------

    private class ReportData
    {
        public DateTime Start { get; init; }
        public List<AppointmentRow> Appointments { get; init; } = new();
        public List<InvoiceRow> Invoices { get; init; } = new();      // all finalized up to "To"
        public List<MoneyRow> Payments { get; init; } = new();
        public List<MoneyRow> Refunds { get; init; } = new();
        public List<FeedbackRow> Feedback { get; init; } = new();

        public IEnumerable<InvoiceRow> InvoicesInPeriod => Invoices.Where(i => i.FinalizedAt >= Start);
    }

    private async Task<ReportData> LoadAsync(ReportQuery query, bool withFeedback = true)
    {
        // One query at a time: the same DbContext cannot run two queries together.
        var appointments = await _repository.GetAppointmentsAsync(query);
        var invoices = await _repository.GetFinalizedInvoicesAsync(query, finalizedInPeriodOnly: false);
        var payments = await _repository.GetPaymentsAsync(query);
        var refunds = await _repository.GetRefundsAsync(query);
        var feedback = withFeedback ? await _repository.GetFeedbackAsync(query, null, null) : new List<FeedbackRow>();

        return new ReportData
        {
            Start = query.Start,
            // Expired holds were never real bookings.
            Appointments = appointments.Where(a => a.Status != AppointmentStatus.Expired).ToList(),
            Invoices = invoices,
            Payments = payments,
            Refunds = refunds,
            Feedback = feedback
        };
    }

    // Groups everything by one key (branch, department or doctor).
    private static List<SummaryRow> Summarize(
        ReportData data,
        Func<AppointmentRow, (string Key, string Name)> appointmentKey,
        Func<InvoiceRow, (string Key, string Name)> invoiceKey,
        Func<MoneyRow, (string Key, string Name)> moneyKey,
        Func<FeedbackRow, (string Key, string Name)?> feedbackKey)
    {
        var rows = new Dictionary<string, SummaryRow>();
        var today = DateTime.Today;

        SummaryRow Row((string Key, string Name) k)
        {
            if (!rows.TryGetValue(k.Key, out var row))
            {
                row = new SummaryRow { Key = k.Key, Name = k.Name };
                rows[k.Key] = row;
            }
            return row;
        }

        foreach (var a in data.Appointments) AddAppointment(Row(appointmentKey(a)), a, today);

        foreach (var i in data.Invoices)
        {
            var row = Row(invoiceKey(i));
            row.Outstanding += i.Outstanding;
            if (i.FinalizedAt >= data.Start)
            {
                row.Revenue += i.Total;
                row.Discount += i.Discount;
                row.Invoices++;
            }
        }

        foreach (var p in data.Payments) Row(moneyKey(p)).Collected += p.Amount;
        foreach (var r in data.Refunds) Row(moneyKey(r)).Refunded += r.Amount;

        foreach (var f in data.Feedback)
        {
            var key = feedbackKey(f);
            if (key is null) continue;
            var row = Row(key.Value);
            row.FeedbackCount++;
            row.RatingTotal += f.Rating;
        }

        return rows.Values
            .OrderByDescending(r => r.Revenue)
            .ThenByDescending(r => r.Appointments)
            .ThenBy(r => r.Name)
            .ToList();
    }

    private static void AddAppointment(SummaryRow row, AppointmentRow a, DateTime today)
    {
        row.Appointments++;

        if (a.Status == AppointmentStatus.Completed) row.Completed++;
        else if (a.Status == AppointmentStatus.Cancelled) row.Cancelled++;
        else if (ReportRules.IsMissed(a.Status, a.SlotDate, today)) row.Missed++;
        else if (AppointmentStatus.Active.Contains(a.Status)) row.Upcoming++;
    }

    private static SummaryRow Totals(ReportData data)
    {
        var total = new SummaryRow { Key = "total", Name = "Total" };
        var today = DateTime.Today;

        foreach (var a in data.Appointments) AddAppointment(total, a, today);

        foreach (var i in data.Invoices)
        {
            total.Outstanding += i.Outstanding;
            if (i.FinalizedAt >= data.Start)
            {
                total.Revenue += i.Total;
                total.Discount += i.Discount;
                total.Invoices++;
            }
        }

        total.Collected = data.Payments.Sum(p => p.Amount);
        total.Refunded = data.Refunds.Sum(r => r.Amount);
        total.FeedbackCount = data.Feedback.Count;
        total.RatingTotal = data.Feedback.Sum(f => (decimal)f.Rating);

        return total;
    }

    private static List<SummaryRow> ByBranch(ReportData d) => Summarize(d,
        a => (a.BranchId.ToString(), a.BranchName),
        i => (i.BranchId.ToString(), i.BranchName),
        m => (m.BranchId.ToString(), m.BranchName),
        f => f.BranchId.HasValue ? (f.BranchId.Value.ToString(), f.BranchName ?? "") : null);

    private static List<SummaryRow> ByDepartment(ReportData d) => Summarize(d,
        a => (a.DepartmentId.ToString(), a.DepartmentName),
        i => (i.DepartmentId?.ToString() ?? "-", i.DepartmentName ?? NoAppointment),
        m => (m.DepartmentId?.ToString() ?? "-", m.DepartmentName ?? NoAppointment),
        f => f.DepartmentId.HasValue ? (f.DepartmentId.Value.ToString(), f.DepartmentName ?? "") : null);

    private static List<SummaryRow> ByDoctor(ReportData d) => Summarize(d,
        a => (a.DoctorId.ToString(), a.DoctorName),
        i => (i.DoctorId?.ToString() ?? "-", i.DoctorName ?? NoAppointment),
        m => (m.DoctorId?.ToString() ?? "-", m.DoctorName ?? NoAppointment),
        f => f.DoctorId.HasValue ? (f.DoctorId.Value.ToString(), f.DoctorName ?? "") : null);

    private static List<DailyRow> Daily(ReportData d, DateTime from, DateTime to)
    {
        var days = new SortedDictionary<DateTime, DailyRow>();
        for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
        {
            days[day] = new DailyRow { Date = day };
        }

        DailyRow? Day(DateTime at) => days.TryGetValue(at.Date, out var row) ? row : null;

        foreach (var a in d.Appointments)
        {
            var row = Day(a.SlotDate);
            if (row is null) continue;
            row.Appointments++;
            if (a.Status == AppointmentStatus.Completed) row.Completed++;
        }

        foreach (var i in d.InvoicesInPeriod)
        {
            var row = Day(i.FinalizedAt);
            if (row is not null) row.Revenue += i.Total;
        }

        foreach (var p in d.Payments)
        {
            var row = Day(p.At);
            if (row is not null) row.Collected += p.Amount;
        }

        foreach (var r in d.Refunds)
        {
            var row = Day(r.At);
            if (row is not null) row.Refunded += r.Amount;
        }

        return days.Values.ToList();
    }

    // ------------------------------------------------------------------
    // Dashboard
    // ------------------------------------------------------------------

    public async Task<ReportDashboard> GetDashboardAsync(ReportFilter filter, ReportScope scope)
    {
        var model = new ReportDashboard { Filter = filter, Scope = scope };
        await LoadOptionsAsync(scope, filter, model.Branches, model.Departments, model.Doctors);

        if (!scope.HasAnyBranch)
        {
            return model;
        }

        var data = await LoadAsync(ToQuery(filter, scope));

        model.Total = Totals(data);
        model.OutstandingInvoices = data.Invoices.Count(i => i.Outstanding > 0);
        model.ByBranch = ByBranch(data);
        model.ByDepartment = ByDepartment(data);
        model.ByDoctor = ByDoctor(data);
        model.Daily = Daily(data, filter.From, filter.To);

        model.StatusCounts = new List<NamedValue>
        {
            new("Completed", model.Total.Completed),
            new("Upcoming", model.Total.Upcoming),
            new("Cancelled", model.Total.Cancelled),
            new("No-show", model.Total.Missed)
        };

        // Busy periods: visits that really happened or are still booked (not cancelled).
        var visits = data.Appointments.Where(a => a.Status != AppointmentStatus.Cancelled).ToList();

        model.BusyHours = visits
            .GroupBy(a => a.StartTime.Hours)
            .OrderBy(g => g.Key)
            .Select(g => new NamedValue(DateTime.Today.AddHours(g.Key).ToString("h tt", CultureInfo.InvariantCulture), g.Count()))
            .ToList();

        var weekOrder = new[] { DayOfWeek.Saturday, DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        model.BusyDays = weekOrder
            .Select(day => new NamedValue(day.ToString()[..3], visits.Count(a => a.SlotDate.DayOfWeek == day)))
            .ToList();

        model.PaymentMethods = data.Payments
            .GroupBy(p => p.Method)
            .OrderByDescending(g => g.Sum(p => p.Amount))
            .Select(g => new NamedValue(PaymentMethod.Label(g.Key), g.Sum(p => p.Amount)))
            .ToList();

        model.BookingSources = data.Appointments
            .GroupBy(a => a.BookingSource)
            .OrderByDescending(g => g.Count())
            .Select(g => new NamedValue(g.Key, g.Count()))
            .ToList();

        return model;
    }

    private async Task LoadOptionsAsync(ReportScope scope, ReportFilter filter,
        List<Branch> branches, List<Department> departments, List<Doctor> doctors)
    {
        if (!scope.HasAnyBranch)
        {
            return;
        }

        var ids = ScopeIds(scope);
        branches.AddRange(await _repository.GetBranchesAsync(ids));

        IReadOnlyCollection<int>? optionIds = filter.BranchId.HasValue ? new List<int> { filter.BranchId.Value } : ids;
        departments.AddRange(await _repository.GetDepartmentsAsync(optionIds));
        doctors.AddRange(await _repository.GetDoctorsAsync(optionIds, filter.DepartmentId));
    }

    // ------------------------------------------------------------------
    // Feedback (FR-60)
    // ------------------------------------------------------------------

    public async Task<FeedbackReport> GetFeedbackReportAsync(ReportFilter filter, ReportScope scope)
    {
        var model = new FeedbackReport { Filter = filter };
        await LoadOptionsAsync(scope, filter, model.Branches, model.Departments, model.Doctors);

        if (!scope.HasAnyBranch)
        {
            return model;
        }

        var query = ToQuery(filter, scope);
        model.Rows = await _repository.GetFeedbackAsync(query, filter.Rating, filter.Category);

        // Completed visits in the same period (for "how many patients answered").
        var appointments = await _repository.GetAppointmentsAsync(query);
        model.CompletedVisits = appointments.Count(a => a.Status == AppointmentStatus.Completed);

        if (model.Rows.Count > 0)
        {
            model.Average = Math.Round((decimal)model.Rows.Average(r => r.Rating), 1);
        }

        model.LowCount = model.Rows.Count(r => r.Rating <= FeedbackRules.LowRating);

        foreach (var row in model.Rows)
        {
            if (row.Rating is >= FeedbackRules.MinRating and <= FeedbackRules.MaxRating)
            {
                model.Stars[row.Rating - 1]++;
            }
        }

        var byCategory = model.Rows.GroupBy(r => r.Category ?? "").ToList();

        model.ByCategory = byCategory
            .OrderByDescending(g => g.Count())
            .Select(g => new NamedValue(FeedbackCategory.Label(g.Key), g.Count()))
            .ToList();

        model.CategoryAverage = byCategory
            .OrderBy(g => g.Average(r => r.Rating))
            .Select(g => new NamedValue(FeedbackCategory.Label(g.Key), Math.Round((decimal)g.Average(r => r.Rating), 1)))
            .ToList();

        model.ByDoctor = model.Rows
            .Where(r => r.DoctorId.HasValue)
            .GroupBy(r => r.DoctorId!.Value)
            .Select(g => new SummaryRow
            {
                Key = g.Key.ToString(),
                Name = g.First().DoctorName ?? "",
                FeedbackCount = g.Count(),
                RatingTotal = g.Sum(r => (decimal)r.Rating)
            })
            .OrderByDescending(r => r.FeedbackCount)
            .ThenByDescending(r => r.AverageRating)
            .ToList();

        return model;
    }

    // ------------------------------------------------------------------
    // Export tables (FR-57)
    // ------------------------------------------------------------------

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
    private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static string Day(DateTime value) => value.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture);
    private static string Time(TimeSpan value) => DateTime.Today.Add(value).ToString("hh:mm tt", CultureInfo.InvariantCulture);

    public async Task<ReportTable?> BuildTableAsync(string report, ReportFilter filter, ReportScope scope)
    {
        if (!ReportType.All.Contains(report) || !scope.HasAnyBranch)
        {
            return null;
        }

        var query = ToQuery(filter, scope);
        var table = new ReportTable
        {
            Title = ReportType.Title(report),
            FileName = $"medicare-{report}-{filter.From:yyyyMMdd}-{filter.To:yyyyMMdd}"
        };

        table.Subtitle.Add($"Period: {Day(filter.From)} to {Day(filter.To)}");
        table.Subtitle.Add("Branch: " + await DescribeBranchesAsync(filter, scope) + await DescribeOtherFiltersAsync(filter, scope));

        switch (report)
        {
            case ReportType.Branch:
            case ReportType.Department:
            case ReportType.Doctor:
            {
                var data = await LoadAsync(query);
                var rows = report == ReportType.Branch ? ByBranch(data)
                         : report == ReportType.Department ? ByDepartment(data)
                         : ByDoctor(data);
                var label = report == ReportType.Branch ? "Branch" : report == ReportType.Department ? "Department" : "Doctor";
                SummaryTable(table, label, rows, Totals(data));
                table.Subtitle.Add("Revenue = finalized invoices. Collected = successful payments. Outstanding = all finalized invoices up to the end date. No-show = not attended.");
                break;
            }

            case ReportType.Daily:
            {
                var data = await LoadAsync(query, withFeedback: false);
                var days = Daily(data, filter.From, filter.To);
                table.Columns.AddRange(new[]
                {
                    new ReportColumn("Date", false, 1.2f), new ReportColumn("Appointments", true), new ReportColumn("Completed", true),
                    new ReportColumn("Revenue", true), new ReportColumn("Collected", true), new ReportColumn("Refunded", true),
                    new ReportColumn("Net collected", true)
                });
                table.Rows.AddRange(days.Select(d => new[]
                {
                    Day(d.Date), Num(d.Appointments), Num(d.Completed), Money(d.Revenue), Money(d.Collected), Money(d.Refunded), Money(d.NetCollected)
                }));
                table.TotalRow = new[]
                {
                    "Total", Num(days.Sum(d => d.Appointments)), Num(days.Sum(d => d.Completed)), Money(days.Sum(d => d.Revenue)),
                    Money(days.Sum(d => d.Collected)), Money(days.Sum(d => d.Refunded)), Money(days.Sum(d => d.NetCollected))
                };
                break;
            }

            case ReportType.Appointments:
            {
                var today = DateTime.Today;
                var list = (await _repository.GetAppointmentsAsync(query))
                    .Where(a => a.Status != AppointmentStatus.Expired).ToList();
                table.Columns.AddRange(new[]
                {
                    new ReportColumn("Appointment No", false, 1.5f), new ReportColumn("Date", false, 1.1f), new ReportColumn("Time", false, 0.8f),
                    new ReportColumn("Patient", false, 1.6f), new ReportColumn("Doctor", false, 1.6f), new ReportColumn("Branch", false, 1.3f),
                    new ReportColumn("Department", false, 1.3f), new ReportColumn("Status", false, 0.9f), new ReportColumn("Source", false, 0.9f),
                    new ReportColumn("Fee", true, 0.8f)
                });
                AddLimited(table, list.Select(a => new[]
                {
                    a.AppointmentNo, Day(a.SlotDate), Time(a.StartTime), a.PatientName, a.DoctorName, a.BranchName, a.DepartmentName,
                    ReportRules.IsMissed(a.Status, a.SlotDate, today) ? "No-show" : a.Status, a.BookingSource, Money(a.ConsultationFee)
                }));
                break;
            }

            case ReportType.Invoices:
            {
                var list = await _repository.GetFinalizedInvoicesAsync(query, finalizedInPeriodOnly: true);
                InvoiceTable(table, list);
                break;
            }

            case ReportType.Payments:
            {
                var payments = await _repository.GetPaymentsAsync(query);
                var refunds = await _repository.GetRefundsAsync(query);
                var all = payments.Concat(refunds).OrderBy(m => m.At).ToList();
                table.Columns.AddRange(new[]
                {
                    new ReportColumn("Date", false, 1.4f), new ReportColumn("Type", false, 0.8f), new ReportColumn("Receipt / Refund", false, 1.1f),
                    new ReportColumn("Invoice No", false, 1.5f), new ReportColumn("Patient", false, 1.6f), new ReportColumn("Branch", false, 1.3f),
                    new ReportColumn("Method", false, 1.1f), new ReportColumn("Amount", true, 1f)
                });
                AddLimited(table, all.Select(m => new[]
                {
                    m.At.ToString("dd-MMM-yyyy hh:mm tt", CultureInfo.InvariantCulture),
                    m.IsRefund ? "Refund" : "Payment",
                    m.IsRefund ? "RF-" + m.Id.ToString("D6") : PaymentRules.ReceiptNo(m.Id),
                    m.InvoiceNo, m.PatientName, m.BranchName, PaymentMethod.Label(m.Method),
                    Money(m.IsRefund ? -m.Amount : m.Amount)
                }));
                table.TotalRow = new[]
                {
                    "Total", "", "", "", $"Collected {Money(payments.Sum(p => p.Amount))}", $"Refunded {Money(refunds.Sum(r => r.Amount))}", "Net",
                    Money(payments.Sum(p => p.Amount) - refunds.Sum(r => r.Amount))
                };
                break;
            }

            case ReportType.Feedback:
            {
                var list = await _repository.GetFeedbackAsync(query, filter.Rating, filter.Category);
                table.Columns.AddRange(new[]
                {
                    new ReportColumn("Date", false, 1f), new ReportColumn("Patient", false, 1.4f), new ReportColumn("Visit", false, 1.4f),
                    new ReportColumn("Doctor", false, 1.4f), new ReportColumn("Branch", false, 1.1f), new ReportColumn("Rating", true, 0.6f),
                    new ReportColumn("Category", false, 1.1f), new ReportColumn("Comment", false, 3.2f)
                });
                AddLimited(table, list.Select(f => new[]
                {
                    Day(f.CreatedAt), f.PatientName, f.AppointmentNo ?? "-", f.DoctorName ?? "-", f.BranchName ?? "-",
                    Num(f.Rating), FeedbackCategory.Label(f.Category), f.Comment ?? ""
                }));
                if (list.Count > 0)
                {
                    table.TotalRow = new[] { $"{list.Count} feedback", "", "", "", "Average", Math.Round(list.Average(f => f.Rating), 1).ToString("0.0", CultureInfo.InvariantCulture), "", "" };
                }
                break;
            }
        }

        return table;
    }

    private static void SummaryTable(ReportTable table, string label, List<SummaryRow> rows, SummaryRow total)
    {
        table.Columns.AddRange(new[]
        {
            new ReportColumn(label, false, 2f), new ReportColumn("Appts", true, 0.7f), new ReportColumn("Completed", true, 0.8f),
            new ReportColumn("Cancelled", true, 0.8f), new ReportColumn("No-show", true, 0.8f), new ReportColumn("No-show %", true, 0.8f),
            new ReportColumn("Revenue", true), new ReportColumn("Discount", true, 0.9f), new ReportColumn("Collected", true),
            new ReportColumn("Refunded", true, 0.9f), new ReportColumn("Net collected", true), new ReportColumn("Outstanding", true),
            new ReportColumn("Rating", true, 0.6f)
        });

        string[] Line(SummaryRow r) => new[]
        {
            r.Name, Num(r.Appointments), Num(r.Completed), Num(r.Cancelled), Num(r.Missed), r.NoShowRate.ToString("0.0", CultureInfo.InvariantCulture),
            Money(r.Revenue), Money(r.Discount), Money(r.Collected), Money(r.Refunded), Money(r.NetCollected), Money(r.Outstanding),
            r.AverageRating?.ToString("0.0", CultureInfo.InvariantCulture) ?? "-"
        };

        table.Rows.AddRange(rows.Select(Line));
        table.TotalRow = Line(total);
    }

    private static void InvoiceTable(ReportTable table, List<InvoiceRow> list)
    {
        table.Columns.AddRange(new[]
        {
            new ReportColumn("Invoice No", false, 1.5f), new ReportColumn("Finalized", false, 1f), new ReportColumn("Patient", false, 1.5f),
            new ReportColumn("Branch", false, 1.2f), new ReportColumn("Doctor", false, 1.4f), new ReportColumn("Status", false, 0.9f),
            new ReportColumn("Subtotal", true, 0.9f), new ReportColumn("Discount", true, 0.8f), new ReportColumn("Tax", true, 0.7f),
            new ReportColumn("Total", true, 0.9f), new ReportColumn("Paid", true, 0.9f), new ReportColumn("Refunded", true, 0.8f),
            new ReportColumn("Outstanding", true, 0.9f)
        });

        AddLimited(table, list.Select(i => new[]
        {
            i.InvoiceNo, Day(i.FinalizedAt), i.PatientName, i.BranchName, i.DoctorName ?? "-", InvoiceStatus.Label(i.Status),
            Money(i.Subtotal), Money(i.Discount), Money(i.Tax), Money(i.Total), Money(i.Paid), Money(i.Refunded), Money(i.Outstanding)
        }));

        table.TotalRow = new[]
        {
            $"{list.Count} invoices", "", "", "", "", "",
            Money(list.Sum(i => i.Subtotal)), Money(list.Sum(i => i.Discount)), Money(list.Sum(i => i.Tax)), Money(list.Sum(i => i.Total)),
            Money(list.Sum(i => i.Paid)), Money(list.Sum(i => i.Refunded)), Money(list.Sum(i => i.Outstanding))
        };
    }

    private static void AddLimited(ReportTable table, IEnumerable<string[]> rows)
    {
        foreach (var row in rows)
        {
            if (table.Rows.Count >= ReportRules.MaxExportRows)
            {
                table.Truncated = true;
                break;
            }
            table.Rows.Add(row);
        }
    }

    private async Task<string> DescribeBranchesAsync(ReportFilter filter, ReportScope scope)
    {
        if (filter.BranchId.HasValue)
        {
            var branch = (await _repository.GetBranchesAsync(new List<int> { filter.BranchId.Value })).FirstOrDefault();
            return branch?.BranchName ?? "-";
        }

        if (scope.AllBranches)
        {
            return "All branches";
        }

        var names = (await _repository.GetBranchesAsync(scope.BranchIds)).Select(b => b.BranchName);
        return "My branches (" + string.Join(", ", names) + ")";
    }

    private async Task<string> DescribeOtherFiltersAsync(ReportFilter filter, ReportScope scope)
    {
        var parts = new List<string>();
        var ids = ScopeIds(scope);

        if (filter.DepartmentId.HasValue)
        {
            var dept = (await _repository.GetDepartmentsAsync(ids)).FirstOrDefault(d => d.DepartmentId == filter.DepartmentId.Value);
            parts.Add("Department: " + (dept?.DepartmentName ?? "-"));
        }

        if (filter.DoctorId.HasValue)
        {
            var doctor = (await _repository.GetDoctorsAsync(ids, null)).FirstOrDefault(d => d.DoctorId == filter.DoctorId.Value);
            parts.Add("Doctor: " + (doctor?.FullName ?? "-"));
        }

        if (filter.Rating.HasValue) parts.Add($"Rating: {filter.Rating} star");
        if (filter.Category is not null) parts.Add("Category: " + FeedbackCategory.Label(filter.Category));

        return parts.Count == 0 ? "" : "   |   " + string.Join("   |   ", parts);
    }

    public byte[] ToCsv(ReportTable table) => ReportCsvWriter.Write(table);

    public byte[] ToPdf(ReportTable table, string generatedBy) => ReportPdfWriter.Write(table, generatedBy);

    public async Task LogExportAsync(string userId, string report, string format, ReportFilter filter, int rows, string? ipAddress)
    {
        _repository.Add(new AuditLog
        {
            UserId = userId,
            Action = ReportAudit.Exported,
            EntityName = "Report",
            EntityId = report,
            NewValues = JsonSerializer.Serialize(new
            {
                Format = format,
                From = filter.From.ToString("yyyy-MM-dd"),
                To = filter.To.ToString("yyyy-MM-dd"),
                filter.BranchId,
                filter.DepartmentId,
                filter.DoctorId,
                Rows = rows
            }),
            IPAddress = ipAddress,
            CreatedAt = DateTime.Now
        });

        await _repository.SaveAsync();
    }

    // ------------------------------------------------------------------
    // Admin home dashboard
    // ------------------------------------------------------------------

    public async Task<AdminDashboard> GetAdminDashboardAsync()
    {
        var now = DateTime.Now;
        var model = new AdminDashboard
        {
            Counts = await _repository.GetAdminCountsAsync(now)
        };

        var query = new ReportQuery { From = now.Date.AddDays(-6), To = now.Date };
        var data = await LoadAsync(query);

        model.Last7Days = Daily(data, query.From, query.To);
        model.TopDepartments = data.Appointments
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .GroupBy(a => a.DepartmentName)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => new NamedValue(g.Key, g.Count()))
            .ToList();

        model.FeedbackCount = data.Feedback.Count;
        model.AverageRating = data.Feedback.Count == 0 ? null : Math.Round((decimal)data.Feedback.Average(f => f.Rating), 1);

        model.RecentAppointments = await _repository.GetRecentAppointmentsAsync(8);
        model.RecentActivity = await _repository.GetRecentAuditAsync(8);

        return model;
    }

    // ------------------------------------------------------------------
    // Branch Manager scope (UserBranch)
    // ------------------------------------------------------------------

    public Task<List<Branch>> GetAllBranchesAsync() => _repository.GetBranchesAsync(null);

    public async Task<List<BranchAccessRow>> GetBranchAccessAsync(IReadOnlyCollection<ApplicationUser> managers)
    {
        var links = await _repository.GetUserBranchesAsync(managers.Select(m => m.Id).ToList());

        return managers
            .OrderBy(m => m.FullName)
            .Select(m => new BranchAccessRow
            {
                UserId = m.Id,
                Name = string.IsNullOrWhiteSpace(m.FullName) ? (m.UserName ?? m.Id) : m.FullName,
                Email = m.Email ?? "",
                Branches = links.Where(l => l.UserId == m.Id).Select(l => l.Branch).ToList()
            })
            .ToList();
    }

    public async Task<SimpleResult> GiveBranchAsync(string managerUserId, int branchId, string adminUserId, string? ipAddress)
    {
        if (!await _repository.BranchExistsAsync(branchId))
        {
            return SimpleResult.Fail("Branch not found.");
        }

        var link = await _repository.FindUserBranchAsync(managerUserId, branchId);
        if (link is not null && link.IsActive)
        {
            return SimpleResult.Fail("This branch is already given to the manager.");
        }

        if (link is null)
        {
            // IsActive has a database default (true). New rows are always active.
            _repository.Add(new UserBranch
            {
                UserId = managerUserId,
                BranchId = branchId,
                IsPrimary = false,
                IsActive = true,
                AssignedAt = DateTime.Now,
                AssignedByUserId = adminUserId
            });
        }
        else
        {
            // Given before and taken away: switch it on again (unique UserId + BranchId).
            link.IsActive = true;
            link.AssignedAt = DateTime.Now;
            link.AssignedByUserId = adminUserId;
        }

        AddAccessAudit(ReportAudit.BranchGiven, managerUserId, branchId, adminUserId, ipAddress);
        await _repository.SaveAsync();
        return SimpleResult.Ok();
    }

    public async Task<SimpleResult> RemoveBranchAsync(string managerUserId, int branchId, string adminUserId, string? ipAddress)
    {
        var link = await _repository.FindUserBranchAsync(managerUserId, branchId);
        if (link is null || !link.IsActive)
        {
            return SimpleResult.Fail("This branch is not given to the manager.");
        }

        // Soft remove (kept for history).
        link.IsActive = false;

        AddAccessAudit(ReportAudit.BranchRemoved, managerUserId, branchId, adminUserId, ipAddress);
        await _repository.SaveAsync();
        return SimpleResult.Ok();
    }

    private void AddAccessAudit(string action, string managerUserId, int branchId, string adminUserId, string? ipAddress)
    {
        _repository.Add(new AuditLog
        {
            UserId = adminUserId,
            Action = action,
            EntityName = nameof(UserBranch),
            EntityId = managerUserId,
            NewValues = JsonSerializer.Serialize(new { ManagerUserId = managerUserId, BranchId = branchId }),
            IPAddress = ipAddress,
            CreatedAt = DateTime.Now
        });
    }
}
