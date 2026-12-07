using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient side of prescriptions: list of own issued prescriptions and the printable copy.
/// Drafts are never shown to the patient.
/// URL: /patient/prescriptions
/// </summary>
[Authorize(Roles = AppRoles.Patient)]
[Route(UrlRewrite.PatientUrl.Prescriptions)]
public class PatientPrescriptionController : Controller
{
    private readonly IPrescriptionFacade _prescriptionFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public PatientPrescriptionController(
        IPrescriptionFacade prescriptionFacade,
        IPatientFacade patientFacade,
        UserManager<ApplicationUser> userManager)
    {
        _prescriptionFacade = prescriptionFacade;
        _patientFacade = patientFacade;
        _userManager = userManager;
    }

    // GET /patient/prescriptions
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        return View(await _prescriptionFacade.GetForPatientAsync(patient.PatientId, finalizedOnly: true));
    }

    // GET /patient/prescriptions/5
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Print(long id)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var details = await _prescriptionFacade.GetDetailsAsync(id);

        // Only own prescriptions, and never a draft.
        if (details is null ||
            details.Prescription.PatientId != patient.PatientId ||
            details.Prescription.Status == PrescriptionStatus.Draft)
        {
            return NotFound();
        }

        return View("~/Views/Prescription/Print.cshtml", new PrescriptionPrintViewModel
        {
            Details = details,
            BackUrl = Url.Action(nameof(Index))!
        });
    }

    private async Task<Patient?> CurrentPatientAsync()
    {
        var userId = _userManager.GetUserId(User);

        return (await _patientFacade.GetAllAsync())
            .FirstOrDefault(p => p.UserId == userId && p.IsActive);
    }
}
