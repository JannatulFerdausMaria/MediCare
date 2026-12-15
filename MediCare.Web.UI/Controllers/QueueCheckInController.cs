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
/// Reception side of Queue &amp; Token (FR-23) and walk-in patients (FR-22, minimal):
/// check in today's confirmed appointments, give walk-in tokens, register walk-in patients,
/// cancel a token, print a token slip.
/// URL: /staff/check-in
/// Task 22 (FR-03): Branch Manager / Receptionist work only on their branches' doctors, appointments and tokens.
/// </summary>
[Authorize(Roles = AppRoles.QueueDesk)]
[BranchGuard(BranchRecord.Assignment, "assignmentId")]
[BranchGuard(BranchRecord.Appointment, "appointmentId")]
[BranchGuard(BranchRecord.QueueToken)]
[Route(UrlRewrite.StaffUrl.CheckIn)]
public class QueueCheckInController : Controller
{
    private readonly IQueueTokenFacade _queueFacade;
    private readonly IDoctorBranchDepartmentFacade _assignmentFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly IAppointmentFacade _appointmentFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public QueueCheckInController(
        IQueueTokenFacade queueFacade,
        IDoctorBranchDepartmentFacade assignmentFacade,
        IPatientFacade patientFacade,
        IAppointmentFacade appointmentFacade,
        UserManager<ApplicationUser> userManager)
    {
        _queueFacade = queueFacade;
        _assignmentFacade = assignmentFacade;
        _patientFacade = patientFacade;
        _appointmentFacade = appointmentFacade;
        _userManager = userManager;
    }

    // GET /staff/check-in?assignmentId=5
    [HttpGet("")]
    public async Task<IActionResult> Index(int? assignmentId)
    {
        // Online holds that ran out should not appear as "confirm first".
        await _appointmentFacade.ExpireOverdueHoldsAsync();

        var rows = await _queueFacade.GetCheckInListAsync(DateTime.Today, assignmentId);
        var walkIns = await _queueFacade.GetWalkInsAsync(DateTime.Today, assignmentId);

        var model = new CheckInViewModel
        {
            Date = DateTime.Today,
            AssignmentId = assignmentId,
            Rows = await HttpContext.FilterByBranchAsync(BranchRecord.Appointment, rows, r => r.Appointment.AppointmentId),
            WalkIns = await HttpContext.FilterByBranchAsync(BranchRecord.Assignment, walkIns, t => t.DoctorBranchDepartmentId)
        };

        ViewBag.Assignments = await AppointmentHelper.AssignmentListAsync(_assignmentFacade, assignmentId,
                                                                          await HttpContext.BranchScopeAsync());
        return View(model);
    }

    // POST /staff/check-in/12  (appointment 12 arrived)
    [HttpPost("{appointmentId:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(long appointmentId, string priority, int? assignmentId)
    {
        var result = await _queueFacade.CheckInAsync(appointmentId, priority, _userManager.GetUserId(User));

        if (result.Success)
        {
            TempData["SuccessMessage"] = $"Checked in. Token #{result.Token!.TokenNumber}.";
            TempData["PrintTokenId"] = result.Token.QueueTokenId.ToString();
        }
        else
        {
            TempData["ErrorMessage"] = result.Error;
        }

        return RedirectToAction(nameof(Index), new { assignmentId });
    }

    // GET /staff/check-in/walk-in?search=017&patientId=3&assignmentId=5
    [HttpGet("walk-in")]
    public async Task<IActionResult> WalkIn(string? search, int? patientId, int? assignmentId)
    {
        var model = new WalkInViewModel
        {
            Search = search?.Trim(),
            AssignmentId = assignmentId
        };

        if (patientId.HasValue)
        {
            var patient = await _patientFacade.GetByIdAsync(patientId.Value);
            model.Patient = patient is { IsActive: true } ? patient : null;
        }
        else if (!string.IsNullOrWhiteSpace(model.Search))
        {
            model.Matches = await _patientFacade.SearchAsync(model.Search);
        }

        ViewBag.Assignments = await AppointmentHelper.AssignmentListAsync(_assignmentFacade, assignmentId,
                                                                          await HttpContext.BranchScopeAsync());
        return View(model);
    }

    // POST /staff/check-in/walk-in
    [HttpPost("walk-in")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WalkIn(int patientId, int? assignmentId, string priority)
    {
        if (!assignmentId.HasValue)
        {
            TempData["ErrorMessage"] = "Please choose a doctor.";
            return RedirectToAction(nameof(WalkIn), new { patientId });
        }

        var result = await _queueFacade.IssueWalkInTokenAsync(patientId, assignmentId.Value, priority,
                                                              _userManager.GetUserId(User));

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(WalkIn), new { patientId, assignmentId });
        }

        TempData["SuccessMessage"] = $"Walk-in token #{result.Token!.TokenNumber} given.";
        TempData["PrintTokenId"] = result.Token.QueueTokenId.ToString();
        return RedirectToAction(nameof(Index));
    }

    // GET /staff/check-in/new-patient?phone=017...
    [HttpGet("new-patient")]
    public IActionResult NewPatient(string? phone, string? name)
    {
        return View(new WalkInPatientViewModel { Phone = phone?.Trim() ?? "", FullName = name?.Trim() ?? "" });
    }

    // POST /staff/check-in/new-patient
    [HttpPost("new-patient")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NewPatient(WalkInPatientViewModel model)
    {
        if (!new[] { "Male", "Female", "Other" }.Contains(model.Gender))
        {
            ModelState.AddModelError(nameof(model.Gender), "Please select gender.");
        }

        if (model.DateOfBirth.HasValue && model.DateOfBirth.Value.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.DateOfBirth), "Date of birth cannot be in the future.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Duplicate check: same phone number already registered?
        if (!model.IgnoreDuplicates)
        {
            model.Duplicates = await _patientFacade.GetByPhoneAsync(model.Phone);

            if (model.Duplicates.Count > 0)
            {
                ModelState.AddModelError(string.Empty,
                    "A patient with this phone number already exists. Select them below, " +
                    "or tick \"Still create a new patient\" (for example a family member using the same phone).");
                return View(model);
            }
        }

        var patient = await _patientFacade.RegisterWalkInAsync(
            model.FullName, model.Phone, model.Gender, model.DateOfBirth, model.Address, model.City);

        TempData["SuccessMessage"] = $"Patient {patient.FullName} ({patient.PatientNo}) registered. Now choose the doctor.";
        return RedirectToAction(nameof(WalkIn), new { patientId = patient.PatientId });
    }

    // POST /staff/check-in/token/7/cancel
    [HttpPost("token/{id:long}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelToken(long id, int? assignmentId)
    {
        var result = await _queueFacade.CancelAsync(id, _userManager.GetUserId(User));

        if (result.Success) TempData["SuccessMessage"] = $"Token #{result.Token!.TokenNumber} cancelled.";
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Index), new { assignmentId });
    }

    // GET /staff/check-in/token/7/slip  (printable)
    [HttpGet("token/{id:long}/slip")]
    public async Task<IActionResult> Slip(long id)
    {
        var token = await _queueFacade.GetDetailsAsync(id);

        if (token is null)
        {
            return NotFound();
        }

        return View(new TokenSlipViewModel
        {
            Token = token,
            Ahead = await _queueFacade.GetPositionAsync(token)
        });
    }
}
