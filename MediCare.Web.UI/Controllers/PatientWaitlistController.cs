using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient side of the waitlist (Task 26, FR-18): my requests, join, take / decline an offered slot, leave.
/// URL: /patient/waitlist
/// </summary>
[Authorize(Roles = AppRoles.Patient)]
[Route(UrlRewrite.PatientUrl.Waitlist)]
public class PatientWaitlistController : Controller
{
    private readonly IAppointmentWaitlistFacade _waitlistFacade;
    private readonly IAppointmentFacade _appointmentFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public PatientWaitlistController(
        IAppointmentWaitlistFacade waitlistFacade,
        IAppointmentFacade appointmentFacade,
        IPatientFacade patientFacade,
        UserManager<ApplicationUser> userManager)
    {
        _waitlistFacade = waitlistFacade;
        _appointmentFacade = appointmentFacade;
        _patientFacade = patientFacade;
        _userManager = userManager;
    }

    // GET /patient/waitlist
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        await _appointmentFacade.ExpireOverdueHoldsAsync();
        return View(await _waitlistFacade.SearchAsync(patient.PatientId, null, null));
    }

    // POST /patient/waitlist/join
    [HttpPost("join")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(int assignmentId, DateTime dateFrom, DateTime dateTo)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var result = await _waitlistFacade.JoinAsync(patient.PatientId, assignmentId, dateFrom, dateTo);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction("Book", "PatientAppointment",
                new { assignmentId, fromDate = dateFrom.ToString("yyyy-MM-dd") });
        }

        TempData["SuccessMessage"] = "You are on the waitlist. We will send an SMS / email when a slot is free.";
        return RedirectToAction(nameof(Index));
    }

    // POST /patient/waitlist/7/accept
    [HttpPost("{id:long}/accept")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(long id)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var result = await _waitlistFacade.AcceptAsync(id, _userManager.GetUserId(User), patient.PatientId);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Appointment confirmed.";
        return RedirectToAction("Details", "PatientAppointment", new { id = result.Appointment!.AppointmentId });
    }

    // POST /patient/waitlist/7/leave   (also declines an open offer)
    [HttpPost("{id:long}/leave")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave(long id)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var result = await _waitlistFacade.LeaveAsync(id, _userManager.GetUserId(User), patient.PatientId);

        if (result.Success) TempData["SuccessMessage"] = "Done. You are not on this waitlist any more.";
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    private async Task<Patient?> CurrentPatientAsync()
    {
        var userId = _userManager.GetUserId(User);

        return (await _patientFacade.GetAllAsync())
            .FirstOrDefault(p => p.UserId == userId && p.IsActive);
    }
}
