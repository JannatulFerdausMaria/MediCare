using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Small helpers shared by the patient and staff appointment screens.
/// </summary>
public static class AppointmentHelper
{
    // Active doctor assignments as "Doctor - Branch - Department (fee)".
    // Task 22: staff screens pass their BranchScope, so only doctors of their branches are listed.
    // Patient screens pass nothing (patients can book in any branch).
    public static async Task<List<SelectListItem>> AssignmentListAsync(
        IDoctorBranchDepartmentFacade assignmentFacade, int? selectedId, BranchScope? scope = null)
    {
        return (await assignmentFacade.GetAllAsync())
            .Where(x => x.IsActive && (x.Doctor?.IsActive ?? false))
            .Where(x => scope is null || scope.CanSee(x.BranchDepartment?.BranchId))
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
