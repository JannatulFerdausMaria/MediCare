using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Public website (no login): Find a Doctor, Departments, Doctor profile with free slots.
/// Booking itself is done by PatientAppointmentController (Task 5), after login.
/// URLs: /doctors, /doctors/5, /departments, /departments/3
/// </summary>
[AllowAnonymous]
public class PublicDoctorController : Controller
{
    private readonly IDoctorDirectoryFacade _directoryFacade;
    private readonly IAppointmentFacade _appointmentFacade;
    private readonly ISystemSettingFacade _settings;

    public PublicDoctorController(
        IDoctorDirectoryFacade directoryFacade,
        IAppointmentFacade appointmentFacade,
        ISystemSettingFacade settings)
    {
        _directoryFacade = directoryFacade;
        _appointmentFacade = appointmentFacade;
        _settings = settings;
    }

    // GET /doctors?search=heart&departmentId=1&specialtyId=2&branchId=1&gender=Female&sort=fee&page=2
    [HttpGet(UrlRewrite.PublicUrl.Doctors)]
    public async Task<IActionResult> Index([FromQuery] DoctorSearchFilter filter)
    {
        filter.Search = filter.Search?.Trim();
        if (filter.Search?.Length > 100) filter.Search = filter.Search[..100];

        var model = new DoctorListViewModel
        {
            Filter = filter,
            Options = await _directoryFacade.GetFilterOptionsAsync(),
            Result = await _directoryFacade.SearchAsync(filter, PublicSiteRules.DoctorsPerPage)
        };

        if (filter.DepartmentId.HasValue)
        {
            model.Department = await _directoryFacade.GetDepartmentAsync(filter.DepartmentId.Value);
        }

        return View(model);
    }

    // GET /departments
    [HttpGet(UrlRewrite.PublicUrl.Departments)]
    public async Task<IActionResult> Departments()
    {
        return View(await _directoryFacade.GetDepartmentsAsync());
    }

    // GET /departments/3  -> doctors of that department
    [HttpGet(UrlRewrite.PublicUrl.Departments + "/{id:int}")]
    public IActionResult Department(int id)
    {
        return RedirectToAction(nameof(Index), new { departmentId = id });
    }

    // GET /doctors/5?at=12&fromDate=2026-12-10
    // Profile + the free slots of one branch/department ("at" = DoctorBranchDepartmentId).
    [HttpGet(UrlRewrite.PublicUrl.Doctors + "/{id:int}")]
    public async Task<IActionResult> Profile(int id, int? at, DateTime? fromDate)
    {
        var doctor = await _directoryFacade.GetDoctorAsync(id);
        if (doctor is null) return NotFound();

        var location = doctor.Locations.FirstOrDefault(l => l.AssignmentId == at)
                       ?? doctor.Locations.FirstOrDefault();

        var model = new DoctorProfileViewModel
        {
            Doctor = doctor,
            Location = location,
            FromDate = ValidFromDate(fromDate, await MaxDaysAheadAsync())
        };

        if (location is not null)
        {
            model.Grid.Slots = await _appointmentFacade.GetBookableSlotsAsync(
                location.AssignmentId, model.FromDate, AppointmentRules.SlotPageDays);

            model.Grid.ActionUrl = Url.Action(nameof(SelectSlot))!;
            model.Grid.ConfirmText = "Book this time?";
            model.Grid.Hidden["assignmentId"] = location.AssignmentId.ToString();
            model.Grid.Hidden["fromDate"] = model.FromDate.ToString("yyyy-MM-dd");

            // Task 26: a full time opens the patient booking page with other free times and the waitlist (login first if needed).
            if (User.Identity?.IsAuthenticated != true || User.IsInRole(AppRoles.Patient))
            {
                model.Grid.FullSlotUrl = $"/{UrlRewrite.PatientUrl.Appointments}/book?assignmentId={location.AssignmentId}" +
                                         $"&fromDate={model.FromDate:yyyy-MM-dd}&wantedSlotId={{0}}";
            }
        }

        return View(model);
    }

    // POST /doctors/select-slot
    // Remembers the choice, then sends the visitor to booking (login first if needed).
    [HttpPost(UrlRewrite.PublicUrl.Doctors + "/select-slot")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectSlot(int assignmentId, long scheduleSlotId, DateTime? fromDate)
    {
        var found = await _directoryFacade.GetLocationAsync(assignmentId);
        if (found is null) return NotFound();

        var booking = new PendingBooking
        {
            AssignmentId = assignmentId,
            SlotId = scheduleSlotId,
            FromDate = ValidFromDate(fromDate, await MaxDaysAheadAsync())
        };

        // Not logged in: remember the choice and go to Login. After login we come back here.
        if (User.Identity?.IsAuthenticated != true)
        {
            PendingBooking.Save(Response, booking);
            TempData["InfoMessage"] =
                $"Please log in or create a free account to book {found.Value.Doctor.FullName}. Your selected time is saved.";

            return RedirectToAction("Login", "Account", new { returnUrl = booking.BookUrl });
        }

        if (User.IsInRole(AppRoles.Patient))
        {
            return Redirect(booking.BookUrl);
        }

        // Reception staff book for a patient from their own screen.
        if (User.IsInRole(AppRoles.SystemAdministrator) ||
            User.IsInRole(AppRoles.BranchManager) ||
            User.IsInRole(AppRoles.Receptionist))
        {
            return Redirect($"/{UrlRewrite.AdminUrl.Appointments}/book?assignmentId={assignmentId}" +
                            $"&fromDate={booking.FromDate:yyyy-MM-dd}");
        }

        TempData["ErrorMessage"] = "Only patient accounts can book online.";
        return RedirectToAction(nameof(Profile), new { id = found.Value.Doctor.DoctorId, at = assignmentId });
    }

    private static DateTime ValidFromDate(DateTime? fromDate, int maxDaysAhead)
    {
        var date = (fromDate ?? DateTime.Today).Date;
        if (date < DateTime.Today) return DateTime.Today;

        var last = DateTime.Today.AddDays(maxDaysAhead);
        return date > last ? last : date;
    }

    // Task 15: "Book at most this many days ahead" setting.
    private Task<int> MaxDaysAheadAsync() => _settings.GetIntAsync(SettingKeys.AppointmentMaxBookingDaysAhead);
}
