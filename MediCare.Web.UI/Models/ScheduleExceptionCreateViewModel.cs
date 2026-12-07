using System;
using System.ComponentModel.DataAnnotations;
using MediCare.Framework;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Form model for a doctor leave / unavailability request.
/// </summary>
public class ScheduleExceptionCreateViewModel
{
    [Required(ErrorMessage = "Please select a doctor assignment.")]
    [Display(Name = "Doctor (Branch - Department)")]
    public int? DoctorBranchDepartmentId { get; set; }

    [Required]
    [Display(Name = "Leave Type")]
    public string ExceptionType { get; set; } = ScheduleExceptionTypes.FullDay;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateTime EndDate { get; set; } = DateTime.Today;

    // Used only for PartialDay leave.
    [DataType(DataType.Time)]
    [Display(Name = "From Time")]
    public TimeSpan? StartTime { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "To Time")]
    public TimeSpan? EndTime { get; set; }

    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;
}
