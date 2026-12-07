using System;
using System.Collections.Generic;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Data for the slot preview page.
/// </summary>
public class SlotPreviewViewModel
{
    public int? DoctorBranchDepartmentId { get; set; }
    public DateTime FromDate { get; set; } = DateTime.Today;
    public int Days { get; set; } = 7;

    // Display text of the selected assignment, e.g. "Dr. Rahim - Dhanmondi - Cardiology".
    public string? AssignmentName { get; set; }

    public List<SlotPreviewItem> Slots { get; set; } = new();
}
