using System.Globalization;
using MediCare.Framework;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Remembers the doctor and time a visitor picked on the public website,
/// so after Login / Register the patient lands back on the same booking.
/// Stored in a short-lived cookie: "assignmentId|slotId|yyyy-MM-dd".
/// </summary>
public class PendingBooking
{
    public int AssignmentId { get; set; }
    public long? SlotId { get; set; }
    public DateTime FromDate { get; set; }

    // The patient booking page with the choice filled in.
    public string BookUrl =>
        $"/{UrlRewrite.PatientUrl.Appointments}/book?assignmentId={AssignmentId}" +
        $"&fromDate={FromDate:yyyy-MM-dd}" +
        (SlotId.HasValue ? $"&slotId={SlotId}" : "");

    public static void Save(HttpResponse response, PendingBooking booking)
    {
        var value = $"{booking.AssignmentId}|{booking.SlotId}|{booking.FromDate:yyyy-MM-dd}";

        response.Cookies.Append(PublicSiteRules.PendingBookingCookie, value, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Expires = DateTimeOffset.UtcNow.AddMinutes(PublicSiteRules.PendingBookingMinutes)
        });
    }

    public static PendingBooking? Read(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(PublicSiteRules.PendingBookingCookie, out var value)
            || string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var parts = value.Split('|');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var assignmentId)) return null;

        long? slotId = long.TryParse(parts[1], out var s) ? s : null;

        var fromDate = DateTime.TryParseExact(parts[2], "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var d) ? d : DateTime.Today;

        if (fromDate < DateTime.Today) fromDate = DateTime.Today;

        return new PendingBooking { AssignmentId = assignmentId, SlotId = slotId, FromDate = fromDate };
    }

    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(PublicSiteRules.PendingBookingCookie);
    }
}
