using MediCare.DataAccess.Models;
using MediCare.Entities;

namespace MediCare.Facade.Models;

/// <summary>
/// What the user picked on the report screen. Dates are whole days (To is included).
/// </summary>
public class ReportFilter
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int? BranchId { get; set; }
    public int? DepartmentId { get; set; }
    public int? DoctorId { get; set; }

    // Feedback screen only.
    public int? Rating { get; set; }
    public string? Category { get; set; }

    public int Days => (To.Date - From.Date).Days + 1;
}

/// <summary>
/// Which branches the logged-in user can see (BR-29).
/// System Administrator: all. Branch Manager: the active UserBranch rows given to them.
/// </summary>
public class ReportScope
{
    public bool AllBranches { get; set; }
    public List<int> BranchIds { get; set; } = new();

    public bool HasAnyBranch => AllBranches || BranchIds.Count > 0;

    public bool CanSee(int branchId) => AllBranches || BranchIds.Contains(branchId);
}

public class NamedValue
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }

    public NamedValue() { }
    public NamedValue(string label, decimal value) { Label = label; Value = value; }
}

/// <summary>
/// One line of a branch / department / doctor summary (also used for the grand total).
/// </summary>
public class SummaryRow
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    // Appointments (slot date in the period). Expired holds are not counted.
    public int Appointments { get; set; }
    public int Completed { get; set; }
    public int Cancelled { get; set; }
    public int Upcoming { get; set; }      // Pending / Confirmed, day not passed yet
    public int Missed { get; set; }        // NoShow, or still Confirmed after the day passed

    // Money (BR-29).
    public decimal Revenue { get; set; }      // finalized invoices in the period
    public decimal Discount { get; set; }
    public decimal Collected { get; set; }    // successful payments in the period
    public decimal Refunded { get; set; }     // completed refunds in the period
    public decimal Outstanding { get; set; }  // all finalized invoices up to the "To" date
    public int Invoices { get; set; }

    // Feedback given in the period.
    public int FeedbackCount { get; set; }
    public decimal RatingTotal { get; set; }

    public decimal NetCollected => Collected - Refunded;

    // Missed out of the visits that should have happened.
    public decimal NoShowRate => Completed + Missed == 0 ? 0 : Math.Round(Missed * 100m / (Completed + Missed), 1);

    public decimal? AverageRating => FeedbackCount == 0 ? null : Math.Round(RatingTotal / FeedbackCount, 1);
}

public class DailyRow
{
    public DateTime Date { get; set; }
    public int Appointments { get; set; }
    public int Completed { get; set; }
    public decimal Revenue { get; set; }
    public decimal Collected { get; set; }
    public decimal Refunded { get; set; }
    public decimal NetCollected => Collected - Refunded;
}

/// <summary>
/// Everything the Reports dashboard shows (FR-56).
/// </summary>
public class ReportDashboard
{
    public ReportFilter Filter { get; set; } = new();
    public ReportScope Scope { get; set; } = new();

    public List<Branch> Branches { get; set; } = new();
    public List<Department> Departments { get; set; } = new();
    public List<Doctor> Doctors { get; set; } = new();

    public SummaryRow Total { get; set; } = new();
    public int OutstandingInvoices { get; set; }

    public List<SummaryRow> ByBranch { get; set; } = new();
    public List<SummaryRow> ByDepartment { get; set; } = new();
    public List<SummaryRow> ByDoctor { get; set; } = new();
    public List<DailyRow> Daily { get; set; } = new();

    public List<NamedValue> StatusCounts { get; set; } = new();
    public List<NamedValue> BusyHours { get; set; } = new();
    public List<NamedValue> BusyDays { get; set; } = new();
    public List<NamedValue> PaymentMethods { get; set; } = new();
    public List<NamedValue> BookingSources { get; set; } = new();
}

/// <summary>
/// Feedback analysis (FR-60): average, 1 to 5 star count, by category, by doctor, and the list.
/// </summary>
public class FeedbackReport
{
    public ReportFilter Filter { get; set; } = new();
    public List<Branch> Branches { get; set; } = new();
    public List<Department> Departments { get; set; } = new();
    public List<Doctor> Doctors { get; set; } = new();

    public List<FeedbackRow> Rows { get; set; } = new();
    public decimal? Average { get; set; }
    public int LowCount { get; set; }
    public int[] Stars { get; set; } = new int[5];            // index 0 = 1 star
    public List<NamedValue> ByCategory { get; set; } = new(); // count
    public List<NamedValue> CategoryAverage { get; set; } = new();
    public List<SummaryRow> ByDoctor { get; set; } = new();
    public int CompletedVisits { get; set; }                  // for the response rate

    public decimal ResponseRate => CompletedVisits == 0 ? 0 : Math.Round(Rows.Count(r => r.AppointmentNo != null) * 100m / CompletedVisits, 1);
}

/// <summary>
/// A report ready to be written as CSV or PDF (FR-57).
/// </summary>
public class ReportTable
{
    public string Title { get; set; } = string.Empty;
    public List<string> Subtitle { get; set; } = new();
    public List<ReportColumn> Columns { get; set; } = new();
    public List<string[]> Rows { get; set; } = new();
    public string[]? TotalRow { get; set; }
    public bool Truncated { get; set; }
    public string FileName { get; set; } = "report";
}

public class ReportColumn
{
    public string Header { get; set; } = string.Empty;
    public bool IsNumber { get; set; }

    // Relative width in the PDF (1 = normal).
    public float Width { get; set; } = 1f;

    public ReportColumn() { }
    public ReportColumn(string header, bool isNumber = false, float width = 1f)
    {
        Header = header;
        IsNumber = isNumber;
        Width = width;
    }
}

/// <summary>
/// Admin home dashboard (real numbers instead of the old fixed ones).
/// </summary>
public class AdminDashboard
{
    public AdminCounts Counts { get; set; } = new();
    public List<DailyRow> Last7Days { get; set; } = new();
    public List<NamedValue> TopDepartments { get; set; } = new();
    public List<AppointmentRow> RecentAppointments { get; set; } = new();
    public List<AuditLog> RecentActivity { get; set; } = new();
    public decimal? AverageRating { get; set; }
    public int FeedbackCount { get; set; }
}

/// <summary>
/// A Branch Manager and the branches they can see in reports.
/// </summary>
public class BranchAccessRow
{
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<Branch> Branches { get; set; } = new();
}

public class SimpleResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }

    public static SimpleResult Ok() => new() { Success = true };
    public static SimpleResult Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>
/// A completed visit on the patient's feedback page.
/// </summary>
public class PatientFeedbackItem
{
    public Appointment Appointment { get; set; } = null!;
    public Feedback? Feedback { get; set; }

    // Why feedback cannot be given (null = it can).
    public string? CannotGiveReason { get; set; }
    public bool CanGive => Feedback is null && CannotGiveReason is null;
}

public class PatientFeedbackPage
{
    public List<PatientFeedbackItem> Waiting { get; set; } = new();   // completed, no feedback yet
    public List<Feedback> Given { get; set; } = new();
}
