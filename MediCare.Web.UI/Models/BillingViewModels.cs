using System.ComponentModel.DataAnnotations;
using MediCare.Entities;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Staff invoice list (filters + rows).
/// </summary>
public class InvoiceListViewModel
{
    public DateTime? Date { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public List<Invoice> Items { get; set; } = new();
}

/// <summary>
/// "Bill a visit": appointments of one day with their invoice (or a Create button).
/// </summary>
public class ToBillViewModel
{
    public DateTime Date { get; set; }
    public List<Appointment> Appointments { get; set; } = new();
}

/// <summary>
/// The invoice screen.
/// </summary>
public class InvoiceScreenViewModel
{
    public InvoiceDetails Details { get; set; } = null!;

    // Price list of the invoice's branch.
    public List<SelectListItem> Services { get; set; } = new();

    // Discount limit (percent) of the logged-in user.
    public decimal DiscountLimit { get; set; }

    public bool CanApprove { get; set; }
    public bool IsRequester { get; set; }

    public ManualItemForm ManualItem { get; set; } = new();
    public DiscountForm Discount { get; set; } = new();
    public string? Error { get; set; }

    // Payment & Refund (Task 11)
    public string CurrentUserId { get; set; } = string.Empty;
    public bool SandboxEnabled { get; set; }

    // Insurance & Claims (Task 18): claims of this invoice and the patient's usable policies.
    // null = the invoice is not finalized yet (no insurance box).
    public InvoiceInsuranceInfo? Insurance { get; set; }

    // Branch Manager outside their branches cannot make / change claims here.
    public bool CanUseInsurance { get; set; }
}

public class ManualItemForm
{
    public string ItemType { get; set; } = InvoiceItemType.Other;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0.01, 1000)]
    public decimal Quantity { get; set; } = 1;

    [Range(0, 1000000)]
    public decimal UnitPrice { get; set; }
}

public class DiscountForm
{
    public string DiscountType { get; set; } = Framework.DiscountType.Percent;

    [Range(0, 1000000)]
    public decimal Value { get; set; }

    [StringLength(300)]
    public string? Reason { get; set; }
}

/// <summary>
/// Printable invoice (staff and patient).
/// </summary>
public class InvoicePrintViewModel
{
    public InvoiceDetails Details { get; set; } = null!;
    public string BackUrl { get; set; } = "/";
}

/// <summary>
/// Price list (BranchService) screens.
/// </summary>
public class ServicePriceListViewModel
{
    public int? BranchId { get; set; }
    public List<SelectListItem> Branches { get; set; } = new();
    public List<BranchService> Items { get; set; } = new();
}

public class ServicePriceFormViewModel
{
    public int BranchServiceId { get; set; }

    [Display(Name = "Branch")]
    public int BranchId { get; set; }

    [Required, StringLength(30)]
    [Display(Name = "Code")]
    public string ServiceCode { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Service name")]
    public string ServiceName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0, 1000000)]
    [Display(Name = "Price")]
    public decimal BasePrice { get; set; }

    public string? BranchName { get; set; }
    public List<SelectListItem> Branches { get; set; } = new();
}
