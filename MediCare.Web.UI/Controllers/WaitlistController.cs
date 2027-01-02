using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Staff side of the waitlist (Task 26, FR-18): who waits for which doctor, add a patient, remove a request.
/// Branch Manager / Receptionist see only the doctors of their branches (Task 22 rule).
/// URL: /admin/waitlist
/// </summary>
[Authorize(Roles = AppRoles.AppointmentDesk)]
[BranchGuard(BranchRecord.Assignment, "assignmentId")]
[Route(UrlRewrite.AdminUrl.Waitlist)]
public class WaitlistController : Controller
{
    private readonly IAppointmentWaitlistFacade _waitlistFacade;
    private readonly IAppointmentFacade _appointmentFacade;
    private readonly IDoctorBranchDepartmentFacade _assignmentFacade;
    private readonly ISystemSettingFacade _settings;
    private readonly UserManager<ApplicationUser> _userManager;

    public WaitlistController(
        IAppointmentWaitlistFacade waitlistFacade,
        IAppointmentFacade appointmentFacade,
        IDoctorBranchDepartmentFacade assignmentFacade,
        ISystemSettingFacade settings,
        UserManager<ApplicationUser> userManager)
    {
        _waitlistFacade = waitlistFacade;
        _appointmentFacade = appointmentFacade;
        _assignmentFacade = assignmentFacade;
        _settings = settings;
        _userManager = userManager;
    }

    // GET /admin/waitlist?assignmentId=5&status=Waiting
    [HttpGet("")]
    public async Task<IActionResult> Index(int? assignmentId, string? status)
    {
        await _appointmentFacade.ExpireOverdueHoldsAsync();

        var all = await _waitlistFacade.SearchAsync(null, assignmentId, null);
        all = await HttpContext.FilterByBranchAsync(BranchRecord.Assignment, all, i => i.Entry.DoctorBranchDepartmentId);

        ViewBag.Assignments = await AppointmentHelper.AssignmentListAsync(_assignmentFacade, assignmentId,
                                                                          await HttpContext.BranchScopeAsync());

        return View(new WaitlistIndexViewModel
        {
            Items = string.IsNullOrEmpty(status) ? all : all.Where(i => i.Status == status).ToList(),
            AssignmentId = assignmentId,
            Status = status ?? "",
            WaitingCount = all.Count(i => i.Status == WaitlistStatus.Waiting),
            OfferedCount = all.Count(i => i.Status == WaitlistStatus.Notified),
            Enabled = await _settings.GetBoolAsync(SettingKeys.WaitlistEnabled),
            ResponseMinutes = await _settings.GetIntAsync(SettingKeys.WaitlistResponseMinutes)
        });
    }

    // POST /admin/waitlist/join   (from the "Book for Patient" page)
    [HttpPost("join")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(int patientId, int assignmentId, DateTime dateFrom, DateTime dateTo)
    {
        var result = await _waitlistFacade.JoinAsync(patientId, assignmentId, dateFrom, dateTo);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction("Book", "Appointment",
                new { patientId, assignmentId, fromDate = dateFrom.ToString("yyyy-MM-dd") });
        }

        TempData["SuccessMessage"] = "The patient is on the waitlist.";
        return RedirectToAction(nameof(Index), new { assignmentId });
    }

    // POST /admin/waitlist/7/remove   (also takes back an open offer)
    [HttpPost("{id:long}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(long id)
    {
        var entry = await _waitlistFacade.GetByIdAsync(id);
        if (entry is null) return NotFound();

        if (!await HttpContext.CanAccessAsync(BranchRecord.Assignment, entry.DoctorBranchDepartmentId))
        {
            return Forbid();
        }

        var result = await _waitlistFacade.LeaveAsync(id, _userManager.GetUserId(User), null);

        if (result.Success) TempData["SuccessMessage"] = "Removed from the waitlist.";
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}
