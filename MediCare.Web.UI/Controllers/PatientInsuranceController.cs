using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient side of Insurance &amp; Claims (Task 18): "My Insurance" shows the patient's policies
/// (coverage, validity) and every claim with its status. Read-only: the reception adds policies and claims.
/// URL: /patient/insurance
/// </summary>
[Authorize(Roles = AppRoles.Patient)]
[Route(UrlRewrite.PatientUrl.Insurance)]
public class PatientInsuranceController : Controller
{
    private readonly IInsurancePolicyFacade _policyFacade;
    private readonly IInsuranceClaimFacade _claimFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public PatientInsuranceController(
        IInsurancePolicyFacade policyFacade,
        IInsuranceClaimFacade claimFacade,
        IPatientFacade patientFacade,
        UserManager<ApplicationUser> userManager)
    {
        _policyFacade = policyFacade;
        _claimFacade = claimFacade;
        _patientFacade = patientFacade;
        _userManager = userManager;
    }

    // GET /patient/insurance
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        return View(new PatientInsuranceViewModel
        {
            Policies = await _policyFacade.GetForPatientAsync(patient.PatientId),
            Claims = await _claimFacade.GetForPatientAsync(patient.PatientId)
        });
    }

    private async Task<Patient?> CurrentPatientAsync()
    {
        var userId = _userManager.GetUserId(User);

        return (await _patientFacade.GetAllAsync())
            .FirstOrDefault(p => p.UserId == userId && p.IsActive);
    }
}
