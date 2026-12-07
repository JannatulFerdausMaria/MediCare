using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Small helpers for the report screens (Task 13).
/// </summary>
public static class ReportHelper
{
    // The filter as URL values, so export links and tabs keep the same filter.
    public static Dictionary<string, string> RouteValues(ReportFilter filter, bool withFeedbackFields = false)
    {
        var values = new Dictionary<string, string>
        {
            ["From"] = filter.From.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["To"] = filter.To.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        if (filter.BranchId.HasValue) values["BranchId"] = filter.BranchId.Value.ToString();
        if (filter.DepartmentId.HasValue) values["DepartmentId"] = filter.DepartmentId.Value.ToString();
        if (filter.DoctorId.HasValue) values["DoctorId"] = filter.DoctorId.Value.ToString();

        if (withFeedbackFields)
        {
            if (filter.Rating.HasValue) values["Rating"] = filter.Rating.Value.ToString();
            if (filter.Category is not null) values["Category"] = filter.Category;
        }

        return values;
    }

    public static Dictionary<string, string> ExportValues(ReportFilter filter, string report, string format)
    {
        var values = RouteValues(filter, report == ReportType.Feedback);
        values["report"] = report;
        values["format"] = format;
        return values;
    }

    // 1,25,000.00 style is confusing for some users; use 125,000.00.
    public static string Money(decimal value) => value.ToString("#,##0.00", CultureInfo.InvariantCulture);

    public static string Short(decimal value) => value.ToString("#,##0", CultureInfo.InvariantCulture);

    // Data for Chart.js, written safely into a <script> block.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.Default   // escapes < > & ' so the JSON cannot close the script tag
    };

    public static string Json(object value) => JsonSerializer.Serialize(value, JsonOptions);

    public static string Stars(int rating) => new string('★', rating) + new string('☆', Math.Max(0, 5 - rating));

    public static string RatingBadge(int rating) => rating <= FeedbackRules.LowRating ? "bg-danger" : rating == 3 ? "bg-warning text-dark" : "bg-success";
}
