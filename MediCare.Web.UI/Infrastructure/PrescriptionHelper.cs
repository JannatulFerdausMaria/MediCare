using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Small helpers shared by the staff and patient prescription screens.
/// </summary>
public static class PrescriptionHelper
{
    public static string BadgeClass(string status) => status switch
    {
        PrescriptionStatus.Draft => "bg-warning text-dark",
        PrescriptionStatus.Finalized => "bg-success",
        PrescriptionStatus.Cancelled => "bg-secondary",
        _ => "bg-light text-dark"
    };

    public static string StatusText(string status) => status switch
    {
        PrescriptionStatus.Cancelled => "Cancelled (revised)",
        _ => status
    };

    // "Napa 500 mg - 1 tablet 1+0+1 x 5 days"
    public static string Line(PrescriptionItem i)
    {
        var name = string.IsNullOrWhiteSpace(i.Strength) ? i.MedicineName : $"{i.MedicineName} {i.Strength}";
        return $"{name} - {i.Dose}, {i.Frequency} x {i.DurationDays} day{(i.DurationDays == 1 ? "" : "s")}";
    }

    // Still valid today?
    public static bool IsActive(Prescription p)
        => p.Status == PrescriptionStatus.Finalized && (!p.ValidUntil.HasValue || p.ValidUntil.Value.Date >= DateTime.Today);
}
