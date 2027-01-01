using System.ComponentModel.DataAnnotations;
using MediCare.Entities;
using MediCare.Facade.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Models;

/// <summary>Task 25: Branch Hours page (one branch, 7 days).</summary>
public class BranchHoursViewModel
{
    public int? BranchId { get; set; }
    public List<BranchDayHours> Days { get; set; } = new();

    // Tick of "save anyway" when booked appointments are outside the new hours.
    public bool Confirmed { get; set; }

    // Only for showing the page (never read from the form).
    [ValidateNever] public List<SelectListItem> Branches { get; set; } = new();
    [ValidateNever] public List<Appointment> Affected { get; set; } = new();
    [ValidateNever] public List<DoctorSchedule> OutsideSchedules { get; set; } = new();
}

/// <summary>Task 25: holiday list.</summary>
public class BranchHolidayListViewModel
{
    public int? BranchId { get; set; }
    public bool Past { get; set; }
    public List<SelectListItem> Branches { get; set; } = new();
    public List<BranchHolidayRow> Items { get; set; } = new();
}

/// <summary>Task 25: add (many branches, date range) or edit (one holiday).</summary>
public class BranchHolidayFormViewModel
{
    public int BranchHolidayId { get; set; }

    [Display(Name = "Branches")]
    public List<int> BranchIds { get; set; } = new();

    [Required(ErrorMessage = "Holiday name is required.")]
    [StringLength(150)]
    [Display(Name = "Holiday name")]
    public string HolidayName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "From date")]
    public DateTime FromDate { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "To date")]
    public DateTime? ToDate { get; set; }

    [StringLength(250)]
    [Display(Name = "Note (optional)")]
    public string? Description { get; set; }

    public bool Confirmed { get; set; }

    [ValidateNever] public string? BranchName { get; set; }
    [ValidateNever] public List<SelectListItem> Branches { get; set; } = new();
    [ValidateNever] public List<Appointment> Affected { get; set; } = new();

    public bool IsEdit => BranchHolidayId > 0;
}
