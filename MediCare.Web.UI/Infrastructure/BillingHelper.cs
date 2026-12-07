using System.Security.Claims;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Small helpers shared by the staff and patient invoice screens.
/// </summary>
public static class BillingHelper
{
    public static string BadgeClass(string status) => status switch
    {
        InvoiceStatus.Draft => "bg-warning text-dark",
        InvoiceStatus.PendingApproval => "bg-info text-dark",
        InvoiceStatus.Unpaid => "bg-danger",
        InvoiceStatus.PartiallyPaid => "bg-primary",
        InvoiceStatus.Paid => "bg-success",
        InvoiceStatus.Cancelled => "bg-secondary",
        _ => "bg-light text-dark"
    };

    // 1,250.00
    public static string Money(decimal amount) => amount.ToString("#,##0.00");

    public static string Qty(decimal quantity) => quantity.ToString("0.##");

    // The logged-in user as the billing engine needs it.
    public static BillingUser ToBillingUser(ClaimsPrincipal user, string userId, string? ipAddress)
    {
        return new BillingUser
        {
            UserId = userId,
            UserName = user.Identity?.Name ?? userId,
            Roles = BillingRules.DiscountRoles.Where(user.IsInRole).ToList(),
            IpAddress = ipAddress
        };
    }
}
