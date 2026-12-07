using MediCare.Facade.Interface;
using MediCare.Framework;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Small helpers shared by the patient and staff appointment screens.
/// </summary>
public static class AppointmentHelper
{
    // Active doctor assignments as "Doctor - Branch - Department (fee)".
    public static async Task<List<SelectListItem>> AssignmentListAsync(
        IDoctorBranchDepartmentFacade assignmentFacade, int? selectedId)
    {
        return (await assignmentFacade.GetAllAsync())
            .Where(x => x.IsActive && (x.Doctor?.IsActive ?? false))
            .OrderBy(x => x.Doctor?.FullName)
            .Select(x => new SelectListItem
            {
                Value = x.DoctorBranchDepartmentId.ToString(),
                Text = $"{x.Doctor?.FullName} - {x.BranchDepartment?.Branch?.BranchName} - " +
                       $"{x.BranchDepartment?.Department?.DepartmentName} (Fee {x.Doctor?.ConsultationFee:0})",
                Selected = x.DoctorBranchDepartmentId == selectedId
            })
            .ToList();
    }

    public static string Time(TimeSpan t) => DateTime.Today.Add(t).ToString("hh:mm tt");

    // Bootstrap badge colour for each status.
    public static string StatusBadge(string status) => status switch
    {
        AppointmentStatus.Pending => "bg-warning text-dark",
        AppointmentStatus.Confirmed => "bg-success",
        AppointmentStatus.Cancelled => "bg-danger",
        AppointmentStatus.Expired => "bg-secondary",
        AppointmentStatus.Completed => "bg-primary",
        _ => "bg-dark"
    };
}
