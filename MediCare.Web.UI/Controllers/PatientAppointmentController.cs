using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient side of the appointment module: book (hold + confirm), my list, cancel, reschedule.
/// URL: /patient/appointments
/// </summary>
[Authorize(Roles = AppRoles.Patient)]
[Route(UrlRewrite.PatientUrl.Appointments)]
public class PatientAppointmentController : Controller
{
    private readonly IAppointmentFacade _appointmentFacade;
    private readonly IDoctorBranchDepartmentFacade _assignmentFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ISystemSettingFacade _settings;
    private readonly ISlotSuggestionFacade _suggestions;

    public PatientAppointmentController(
        IAppointmentFacade appointmentFacade,
        IDoctorBranchDepartmentFacade assignmentFacade,
        IPatientFacade patientFacade,
        UserManager<ApplicationUser> userManager,
        ISystemSettingFacade settings,
        ISlotSuggestionFacade suggestions)
    {
        _appointmentFacade = appointmentFacade;
        _assignmentFacade = assignmentFacade;
        _patientFacade = patientFacade;
        _userManager = userManager;
        _settings = settings;
        _suggestions = suggestions;
    }

    // GET /patient/appointments
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        await _appointmentFacade.ExpireOverdueHoldsAsync();
        var list = await _appointmentFacade.SearchAsync(patient.PatientId, null, null, null);

        return View(list);
    }

    // GET /patient/appointments/book?assignmentId=5&fromDate=2026-12-05&slotId=88
    // slotId comes from the public website (the time picked before login).
    // wantedSlotId = a full time the patient clicked: shows other free times and the waitlist (Task 26).
    [HttpGet("book")]
    public async Task<IActionResult> Book(int? assignmentId, DateTime? fromDate, long? slotId, long? wantedSlotId)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var model = new AppointmentBookViewModel
        {
            Patient = patient,
            AssignmentId = assignmentId,
            FromDate = ValidFromDate(fromDate)
        };

        await LoadSlotsAsync(model, Url.Action(nameof(Book))!);
        var holdMinutes = await _settings.GetIntAsync(SettingKeys.AppointmentHoldMinutes);   // Task 15 setting
        model.Grid.ConfirmText = $"Hold this slot for {holdMinutes} minutes?";

        if (slotId.HasValue && model.AssignmentId.HasValue)
        {
            model.SelectedSlot = model.Grid.Slots.FirstOrDefault(s => s.ScheduleSlotId == slotId.Value && s.CanBook);
            model.SelectedSlotGone = model.SelectedSlot is null;
            model.Grid.SelectedSlotId = model.SelectedSlot?.ScheduleSlotId;

            if (model.SelectedSlotGone) wantedSlotId ??= slotId;
        }

        // Task 26: full times open the "other free times / waitlist" panel.
        model.Grid.FullSlotUrl = SlotAlternativesHelper.FullSlotUrl(Url.Action(nameof(Book))!, model);
        model.Alternatives = await SlotAlternativesHelper.BuildAsync(model, wantedSlotId, _suggestions, _settings,
            Url.Action(nameof(Book))!, Url.Action("Join", "PatientWaitlist")!);

        if (model.Alternatives is not null)
        {
            model.Alternatives.ConfirmText = model.Grid.ConfirmText;
        }

        return View(model);
    }

    // POST /patient/appointments/book  (holds the slot, status Pending)
    [HttpPost("book")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(long scheduleSlotId, int? assignmentId, DateTime? fromDate)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var result = await _appointmentFacade.HoldAsync(patient.PatientId, scheduleSlotId, _userManager.GetUserId(User));

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Book),
                new { assignmentId, fromDate = fromDate?.ToString("yyyy-MM-dd"), wantedSlotId = scheduleSlotId });
        }

        // The choice from the public website is used now; forget it.
        PendingBooking.Clear(Response);

        var holdMinutes = await _settings.GetIntAsync(SettingKeys.AppointmentHoldMinutes);   // Task 15 setting
        TempData["SuccessMessage"] =
            $"Slot held. Please press Confirm within {holdMinutes} minutes.";
        return RedirectToAction(nameof(Details), new { id = result.Appointment!.AppointmentId });
    }

    // GET /patient/appointments/12
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        await _appointmentFacade.ExpireOverdueHoldsAsync();
        var appointment = await _appointmentFacade.GetDetailsAsync(id);

        if (appointment is null || appointment.PatientId != patient.PatientId)
        {
            return NotFound();
        }

        return View(appointment);
    }

    // POST /patient/appointments/12/confirm
    [HttpPost("{id:long}/confirm")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(long id)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var result = await _appointmentFacade.ConfirmAsync(id, _userManager.GetUserId(User), patient.PatientId);
        SetMessage(result.Success, "Appointment confirmed.", result.Error);

        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /patient/appointments/12/cancel
    [HttpPost("{id:long}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(long id, string reason)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var result = await _appointmentFacade.CancelAsync(id, reason, _userManager.GetUserId(User), patient.PatientId);
        SetMessage(result.Success, "Appointment cancelled.", result.Error);

        return RedirectToAction(nameof(Details), new { id });
    }

    // GET /patient/appointments/12/reschedule
    [HttpGet("{id:long}/reschedule")]
    public async Task<IActionResult> Reschedule(long id, DateTime? fromDate)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var appointment = await _appointmentFacade.GetDetailsAsync(id);

        if (appointment is null || appointment.PatientId != patient.PatientId)
        {
            return NotFound();
        }

        var model = new AppointmentBookViewModel
        {
            Patient = patient,
            Appointment = appointment,
            AssignmentId = appointment.ScheduleSlot.DoctorBranchDepartmentId,
            FromDate = ValidFromDate(fromDate)
        };

        await LoadSlotsAsync(model, Url.Action(nameof(Reschedule), new { id })!);
        model.Grid.ConfirmText = "Move the appointment to this time?";
        model.Grid.CurrentSlotId = appointment.ScheduleSlotId;

        return View(model);
    }

    // POST /patient/appointments/12/reschedule
    [HttpPost("{id:long}/reschedule")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(long id, long scheduleSlotId)
    {
        var patient = await CurrentPatientAsync();
        if (patient is null) return NotFound("Patient profile was not found.");

        var result = await _appointmentFacade.RescheduleAsync(id, scheduleSlotId, _userManager.GetUserId(User), patient.PatientId);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Reschedule), new { id });
        }

        TempData["SuccessMessage"] = "Appointment rescheduled.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- helpers ----------------

    private async Task<Patient?> CurrentPatientAsync()
    {
        var userId = _userManager.GetUserId(User);

        return (await _patientFacade.GetAllAsync())
            .FirstOrDefault(p => p.UserId == userId && p.IsActive);
    }

    private async Task LoadSlotsAsync(AppointmentBookViewModel model, string postUrl)
    {
        var assignments = await AppointmentHelper.AssignmentListAsync(_assignmentFacade, model.AssignmentId);
        ViewBag.Assignments = assignments;

        if (model.AssignmentId.HasValue)
        {
            model.AssignmentName = assignments
                .FirstOrDefault(x => x.Value == model.AssignmentId.Value.ToString())?.Text;

            model.Grid.Slots = await _appointmentFacade.GetBookableSlotsAsync(
                model.AssignmentId.Value, model.FromDate, AppointmentRules.SlotPageDays);
        }

        model.Grid.ActionUrl = postUrl;
        model.Grid.Hidden["assignmentId"] = model.AssignmentId?.ToString() ?? "";
        model.Grid.Hidden["fromDate"] = model.FromDate.ToString("yyyy-MM-dd");
    }

    private static DateTime ValidFromDate(DateTime? fromDate)
    {
        var date = (fromDate ?? DateTime.Today).Date;
        return date < DateTime.Today ? DateTime.Today : date;
    }

    private void SetMessage(bool success, string okText, string? error)
    {
        if (success) TempData["SuccessMessage"] = okText;
        else TempData["ErrorMessage"] = error;
    }
}
