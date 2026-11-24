
using MediCare.DataAccess;
using MediCare.Entities;
using MediCare.Web.UI.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.UI.Controllers;

[Authorize(Roles = "Patient")]
public class PatientDashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PatientDashboardController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // Get the currently authenticated patient.
        var user = await _userManager.GetUserAsync(User);

        if (user == null || !user.IsActive)
            return Forbid();

        // Find the patient's profile.
        var patient = await _context.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == user.Id);

        if (patient == null)
            return NotFound("Patient profile was not found.");

        var today = DateTime.Today;

        // Count all appointments belonging to this patient.
        var totalAppointments = await _context.Appointments
            .CountAsync(a => a.PatientId == patient.PatientId);

        // Count upcoming pending and confirmed appointments.
        var upcomingAppointments = await _context.Appointments
            .CountAsync(a =>
                a.PatientId == patient.PatientId &&
                (a.Status == "Pending" ||
                 a.Status == "Confirmed") &&
                a.ScheduleSlot.SlotDate >= today);

        // Count completed consultations.
        var completedVisits = await _context.Consultations
            .CountAsync(c =>
                c.PatientId == patient.PatientId &&
                c.Status == "Completed");

        // Count finalized prescriptions that are still valid.
        var activePrescriptions = await _context.Prescriptions
            .CountAsync(p =>
                p.PatientId == patient.PatientId &&
                p.Status == "Finalized" &&
                (!p.ValidUntil.HasValue ||
                 p.ValidUntil.Value >= today));

        // Prepare dashboard data.
        var model = new PatientDashboardViewModel
        {
            FullName = patient.FullName,
            PatientNo = patient.PatientNo,
            Email = patient.Email,
            Phone = patient.Phone,

            TotalAppointments = totalAppointments,
            UpcomingAppointments = upcomingAppointments,
            CompletedVisits = completedVisits,
            ActivePrescriptions = activePrescriptions
        };

        return View(model);
    }
}
