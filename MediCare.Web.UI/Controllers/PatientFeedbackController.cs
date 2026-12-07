using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient feedback after a completed visit (Task 13, FR-60).
/// URL: /patient/feedback
/// </summary>
[Authorize(Roles = AppRoles.Patient)]
[Route(UrlRewrite.PatientUrl.Feedback)]
public class PatientFeedbackController : Controller
{
    private readonly IFeedbackFacade _feedbackFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public PatientFeedbackController(
        IFeedbackFacade feedbackFacade,
        IPatientFacade patientFacade,
        UserManager<ApplicationUser> userManager)
    {
        _feedbackFacade = feedbackFacade;
        _patientFacade = patientFacade;
        _userManager = userManager;
    }

    // GET /patient/feedback
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        return View(await _feedbackFacade.GetPatientPageAsync(patient.PatientId));
    }

    // GET /patient/feedback/15  (15 = AppointmentId)
    [HttpGet("{appointmentId:long}")]
    public async Task<IActionResult> Give(long appointmentId)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var item = await _feedbackFacade.GetPatientItemAsync(patient.PatientId, appointmentId);
        if (item is null) return NotFound();

        return View(item);
    }

    // POST /patient/feedback/15
    [HttpPost("{appointmentId:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Give(long appointmentId, int rating, string? category, string? comment)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var result = await _feedbackFacade.GiveAsync(patient.PatientId, appointmentId, rating, category, comment,
            _userManager.GetUserId(User)!, HttpContext.Connection.RemoteIpAddress?.ToString());

        if (!result.Success)
        {
            var item = await _feedbackFacade.GetPatientItemAsync(patient.PatientId, appointmentId);
            if (item is null) return NotFound();

            ViewBag.Error = result.Error;
            ViewBag.Rating = rating;
            ViewBag.Category = category;
            ViewBag.Comment = comment;
            return View(item);
        }

        TempData["SuccessMessage"] = "Thank you! Your feedback was saved.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<Patient?> CurrentPatientAsync()
    {
        var userId = _userManager.GetUserId(User);

        return (await _patientFacade.GetAllAsync())
            .FirstOrDefault(p => p.UserId == userId && p.IsActive);
    }
}
