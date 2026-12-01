
using System;
using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.UI.Models;

public class DoctorBranchDepartmentCreateViewModel
{
    [Required]
    [Display(Name = "Doctor")]
    public int DoctorId { get; set; }

    [Required]
    [Display(Name = "Branch Department")]
    public int BranchDepartmentId { get; set; }

    [Display(Name = "Primary Assignment")]
    public bool IsPrimary { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateTime? EndDate { get; set; }
}
