using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient side of referrals (Task 17): "My Referrals" with status, and a button to book
/// a visit with the referred doctor (or with a doctor of the referred department).
/// URL: /patient/referrals
/// </summary>
[Authorize(Roles = AppRoles.Patient)]
[Route(UrlRewrite.PatientUrl.Referrals)]
public class PatientReferralController : Controller
{
    private readonly IReferralFacade _referralFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public PatientReferralController(
        IReferralFacade referralFacade,
        IPatientFacade patientFacade,
        UserManager<ApplicationUser> userManager)
    {
        _referralFacade = referralFacade;
        _patientFacade = patientFacade;
        _userManager = userManager;
    }

    // GET /patient/referrals
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        return View(await _referralFacade.GetForPatientAsync(patient.PatientId));
    }

    private async Task<Patient?> CurrentPatientAsync()
    {
        var userId = _userManager.GetUserId(User);

        return (await _patientFacade.GetAllAsync())
            .FirstOrDefault(p => p.UserId == userId && p.IsActive);
    }
}
