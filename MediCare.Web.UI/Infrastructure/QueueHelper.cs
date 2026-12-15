using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Small helpers for the Queue &amp; Token screens (Task 7).
/// </summary>
public static class QueueHelper
{
    // Bootstrap badge colour for each token status.
    public static string StatusBadge(string status) => status switch
    {
        QueueStatus.Waiting => "bg-warning text-dark",
        QueueStatus.Called => "bg-success",
        QueueStatus.Completed => "bg-primary",
        QueueStatus.Skipped => "bg-secondary",
        QueueStatus.Cancelled => "bg-danger",
        _ => "bg-dark"
    };

    public static string PriorityBadge(string priority) =>
        priority == QueuePriority.Urgent ? "bg-danger" : "bg-light text-dark border";

    /// <summary>
    /// Doctor assignments a user may run the queue for.
    /// A Doctor whose login is linked to a Doctor record (Doctor.UserId) sees only their own;
    /// everyone else (Admin, Branch Manager, Nurse, or a doctor login that is not linked yet) sees all active ones.
    /// Task 22: and only the assignments in the user's branches (BranchScope).
    /// </summary>
    public static async Task<List<SelectListItem>> QueueAssignmentListAsync(
        IDoctorBranchDepartmentFacade assignmentFacade, string? userId, bool isDoctorOnly, int? selectedId,
        BranchScope? scope = null)
    {
        var active = (await assignmentFacade.GetAllAsync())
            .Where(x => x.IsActive && (x.Doctor?.IsActive ?? false))
            .Where(x => scope is null || scope.CanSee(x.BranchDepartment?.BranchId))
            .ToList();

        if (isDoctorOnly && userId is not null)
        {
            var mine = active.Where(x => x.Doctor?.UserId == userId).ToList();

            if (mine.Count > 0)
            {
                active = mine;
            }
        }

        return active
            .OrderBy(x => x.Doctor?.FullName)
            .Select(x => new SelectListItem
            {
                Value = x.DoctorBranchDepartmentId.ToString(),
                Text = $"{x.Doctor?.FullName} - {x.BranchDepartment?.Branch?.BranchName} - " +
                       $"{x.BranchDepartment?.Department?.DepartmentName}",
                Selected = x.DoctorBranchDepartmentId == selectedId
            })
            .ToList();
    }
}
