using System;
using System.ComponentModel.DataAnnotations;
using MediCare.Framework;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Form model for creating and editing a doctor's weekly schedule.
/// </summary>
public class DoctorScheduleViewModel
{
    // 0 when creating a new schedule.
    public int DoctorScheduleId { get; set; }

    [Required(ErrorMessage = "Please select a doctor assignment.")]
    [Display(Name = "Doctor (Branch - Department)")]
    public int? DoctorBranchDepartmentId { get; set; }

    // Same numbers as System.DayOfWeek: 0 = Sunday ... 6 = Saturday.
    [Required]
    [Range(0, 6)]
    [Display(Name = "Day of Week")]
    public byte DayOfWeek { get; set; } = 0;

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Start Time")]
    public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "End Time")]
    public TimeSpan EndTime { get; set; } = new TimeSpan(13, 0, 0);

    [Required]
    [Range(ScheduleRules.MinSlotMinutes, ScheduleRules.MaxSlotMinutes,
        ErrorMessage = "Slot duration must be between 5 and 120 minutes.")]
    [Display(Name = "Slot Duration (minutes)")]
    public short SlotDurationMinutes { get; set; } = 15;

    [Required]
    [Range(1, ScheduleRules.MaxCapacityPerSlot,
        ErrorMessage = "Capacity must be between 1 and 50.")]
    [Display(Name = "Patients per Slot")]
    public short Capacity { get; set; } = 1;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Effective From")]
    public DateTime EffectiveFrom { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Effective To (optional)")]
    public DateTime? EffectiveTo { get; set; }
}
