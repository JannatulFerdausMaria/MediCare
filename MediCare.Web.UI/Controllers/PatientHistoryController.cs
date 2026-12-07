using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient history timeline (FR-30): every consultation of a patient, newest first,
/// with vitals, current notes and amendment history.
/// URL: /staff/patient-history
/// </summary>
[Authorize(Roles = AppRoles.ClinicalTeam)]
[Route(UrlRewrite.StaffUrl.PatientHistory)]
public class PatientHistoryController : Controller
{
    private readonly IConsultationFacade _consultationFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly IPrescriptionFacade _prescriptionFacade;

    public PatientHistoryController(
        IConsultationFacade consultationFacade,
        IPatientFacade patientFacade,
        IPrescriptionFacade prescriptionFacade)
    {
        _consultationFacade = consultationFacade;
        _patientFacade = patientFacade;
        _prescriptionFacade = prescriptionFacade;
    }

    // GET /staff/patient-history?search=karim
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search)
    {
        var model = new PatientHistoryViewModel { Search = search?.Trim() };

        if (!string.IsNullOrWhiteSpace(model.Search))
        {
            model.Matches = await _patientFacade.SearchAsync(model.Search);
        }

        return View(model);
    }

    // GET /staff/patient-history/15?fromConsultationId=12
    [HttpGet("{patientId:int}")]
    public async Task<IActionResult> Timeline(int patientId, long? fromConsultationId)
    {
        var history = await _consultationFacade.GetPatientHistoryAsync(patientId);

        if (history is null)
        {
            return NotFound();
        }

        return View(new PatientHistoryViewModel
        {
            History = history,
            FromConsultationId = fromConsultationId,
            Prescriptions = await _prescriptionFacade.GetForPatientAsync(patientId, finalizedOnly: false),
            Allergies = await _prescriptionFacade.GetKnownAllergiesAsync(patientId)
        });
    }
}
