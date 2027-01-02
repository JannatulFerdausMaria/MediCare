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
/// Staff side of the appointment module (Admin, Branch Manager, Receptionist):
/// list, book for a patient, confirm, cancel, reschedule, status history.
/// URL: /admin/appointments
/// Task 22 (FR-03): Branch Manager / Receptionist see and change only appointments of their branches.
/// </summary>
[Authorize(Roles = AppRoles.AppointmentDesk)]
[BranchGuard(BranchRecord.Appointment)]
[BranchGuard(BranchRecord.Assignment, "assignmentId")]
[BranchGuard(BranchRecord.ScheduleSlot, "scheduleSlotId")]
[Route(UrlRewrite.AdminUrl.Appointments)]
public class AppointmentController : Controller
{
    private readonly IAppointmentFacade _appointmentFacade;
    private readonly IDoctorBranchDepartmentFacade _assignmentFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ISlotSuggestionFacade _suggestions;
    private readonly ISystemSettingFacade _settings;

    public AppointmentController(
        IAppointmentFacade appointmentFacade,
        IDoctorBranchDepartmentFacade assignmentFacade,
        IPatientFacade patientFacade,
        UserManager<ApplicationUser> userManager,
        ISlotSuggestionFacade suggestions,
        ISystemSettingFacade settings)
    {
        _appointmentFacade = appointmentFacade;
        _assignmentFacade = assignmentFacade;
        _patientFacade = patientFacade;
        _userManager = userManager;
        _suggestions = suggestions;
        _settings = settings;
    }

    // GET /admin/appointments?date=2026-12-05&status=Confirmed&assignmentId=5
    [HttpGet("")]
    public async Task<IActionResult> Index(DateTime? date, string? status, int? assignmentId)
    {
        await _appointmentFacade.ExpireOverdueHoldsAsync();

        var list = await _appointmentFacade.SearchAsync(null, date, status, assignmentId);
        list = await HttpContext.FilterByBranchAsync(BranchRecord.Appointment, list, a => a.AppointmentId);

        ViewBag.Assignments = await AppointmentHelper.AssignmentListAsync(_assignmentFacade, assignmentId,
                                                                          await HttpContext.BranchScopeAsync());
        ViewBag.Date = date?.ToString("yyyy-MM-dd");
        ViewBag.Status = status ?? "";

        return View(list);
    }

    // GET /admin/appointments/book?search=017&patientId=3&assignmentId=5&fromDate=2026-12-05
    // wantedSlotId = a full time that was clicked: shows other free times and the waitlist (Task 26).
    [HttpGet("book")]
    public async Task<IActionResult> Book(string? search, int? patientId, int? assignmentId, DateTime? fromDate, long? wantedSlotId)
    {
        var model = new AppointmentBookViewModel
        {
            Search = search?.Trim(),
            AssignmentId = assignmentId,
            FromDate = ValidFromDate(fromDate)
        };

        var patients = (await _patientFacade.GetAllAsync()).Where(p => p.IsActive).ToList();

        if (patientId.HasValue)
        {
            model.Patient = patients.FirstOrDefault(p => p.PatientId == patientId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(model.Search))
        {
            var q = model.Search;
            model.PatientMatches = patients
                .Where(p => p.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                            p.Phone.Contains(q) ||
                            p.PatientNo.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                            (p.Email ?? "").Contains(q, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.FullName)
                .Take(20)
                .ToList();
        }

        if (model.Patient is not null)
        {
            await LoadSlotsAsync(model, Url.Action(nameof(Book))!);
            model.Grid.Hidden["patientId"] = model.Patient.PatientId.ToString();
            model.Grid.ConfirmText = $"Book this slot for {model.Patient.FullName}?";

            // Task 26: only doctors of the user's own branches are suggested.
            var scope = await HttpContext.BranchScopeAsync();
            model.Grid.FullSlotUrl = SlotAlternativesHelper.FullSlotUrl(Url.Action(nameof(Book))!, model, model.Patient.PatientId);
            model.Alternatives = await SlotAlternativesHelper.BuildAsync(model, wantedSlotId, _suggestions, _settings,
                Url.Action(nameof(Book))!, Url.Action("Join", "Waitlist")!, model.Patient.PatientId, scope.CanSee);

            if (model.Alternatives is not null)
            {
                model.Alternatives.ConfirmText = model.Grid.ConfirmText;
            }
        }

        return View(model);
    }

    // POST /admin/appointments/book  (confirmed at once)
    [HttpPost("book")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int patientId, long scheduleSlotId, int? assignmentId, DateTime? fromDate)
    {
        var result = await _appointmentFacade.BookByStaffAsync(patientId, scheduleSlotId, _userManager.GetUserId(User)!);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Book),
                new { patientId, assignmentId, fromDate = fromDate?.ToString("yyyy-MM-dd"), wantedSlotId = scheduleSlotId });
        }

        TempData["SuccessMessage"] = $"Appointment {result.Appointment!.AppointmentNo} booked and confirmed.";
        return RedirectToAction(nameof(Details), new { id = result.Appointment.AppointmentId });
    }

    // GET /admin/appointments/12
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        await _appointmentFacade.ExpireOverdueHoldsAsync();
        var appointment = await _appointmentFacade.GetDetailsAsync(id);

        return appointment is null ? NotFound() : View(appointment);
    }

    // POST /admin/appointments/12/confirm  (confirm a patient's held booking)
    [HttpPost("{id:long}/confirm")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(long id)
    {
        var result = await _appointmentFacade.ConfirmAsync(id, _userManager.GetUserId(User), null);
        SetMessage(result.Success, "Appointment confirmed.", result.Error);

        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /admin/appointments/12/cancel
    [HttpPost("{id:long}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(long id, string reason)
    {
        var result = await _appointmentFacade.CancelAsync(id, reason, _userManager.GetUserId(User), null);
        SetMessage(result.Success, "Appointment cancelled.", result.Error);

        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /admin/appointments/12/no-show   (Task 27)
    [HttpPost("{id:long}/no-show")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NoShow(long id)
    {
        var result = await _appointmentFacade.MarkNoShowAsync(id, _userManager.GetUserId(User)!);
        SetMessage(result.Success, "Marked as no-show.", result.Error);

        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /admin/appointments/12/waive-no-show   (Task 27)
    [HttpPost("{id:long}/waive-no-show")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WaiveNoShow(long id, string reason)
    {
        var result = await _appointmentFacade.WaiveNoShowAsync(id, reason, _userManager.GetUserId(User)!);
        SetMessage(result.Success, "No-show waived.", result.Error);

        return RedirectToAction(nameof(Details), new { id });
    }

    // GET /admin/appointments/12/reschedule
    [HttpGet("{id:long}/reschedule")]
    public async Task<IActionResult> Reschedule(long id, DateTime? fromDate)
    {
        var appointment = await _appointmentFacade.GetDetailsAsync(id);

        if (appointment is null)
        {
            return NotFound();
        }

        var model = new AppointmentBookViewModel
        {
            Patient = appointment.Patient,
            Appointment = appointment,
            AssignmentId = appointment.ScheduleSlot.DoctorBranchDepartmentId,
            FromDate = ValidFromDate(fromDate)
        };

        await LoadSlotsAsync(model, Url.Action(nameof(Reschedule), new { id })!);
        model.Grid.ConfirmText = "Move the appointment to this time?";
        model.Grid.CurrentSlotId = appointment.ScheduleSlotId;

        return View(model);
    }

    // POST /admin/appointments/12/reschedule
    [HttpPost("{id:long}/reschedule")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(long id, long scheduleSlotId)
    {
        var result = await _appointmentFacade.RescheduleAsync(id, scheduleSlotId, _userManager.GetUserId(User), null);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Reschedule), new { id });
        }

        TempData["SuccessMessage"] = "Appointment rescheduled.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- helpers ----------------

    private async Task LoadSlotsAsync(AppointmentBookViewModel model, string postUrl)
    {
        var assignments = await AppointmentHelper.AssignmentListAsync(_assignmentFacade, model.AssignmentId,
                                                                      await HttpContext.BranchScopeAsync());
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
