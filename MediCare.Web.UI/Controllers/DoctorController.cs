using MediCare.Entities;
using MediCare.Facade.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

[Authorize(Roles = "SystemAdministrator")]
[Route("Doctor")]
public class DoctorController : Controller
{
    private readonly IDoctorFacade _doctorFacade;

    public DoctorController(IDoctorFacade doctorFacade)
    {
        _doctorFacade = doctorFacade;
    }

    // Display all active doctors.
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var doctors = await _doctorFacade.GetAllAsync();

        var activeDoctors = doctors
            .Where(d => d.IsActive)
            .OrderBy(d => d.FullName);

        return View(activeDoctors);
    }

    // Display the doctor creation form.
    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View();
    }

    // Save a new doctor.
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Doctor doctor)
    {
        // DoctorCode and RegistrationNumber have UNIQUE indexes in the database.
        // Check them first so the user sees a friendly message instead of an error page.
        await ValidateUniqueFieldsAsync(doctor.DoctorCode, doctor.RegistrationNumber, null);

        if (!ModelState.IsValid)
            return View(doctor);

        doctor.IsActive = true;
        doctor.CreatedAt = DateTime.Now;
        doctor.UpdatedAt = null;

        await _doctorFacade.AddAsync(doctor);

        TempData["SuccessMessage"] =
            "Doctor created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Display the doctor editing form.
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var doctor = await _doctorFacade.GetByIdAsync(id);

        if (doctor == null || !doctor.IsActive)
            return NotFound();

        return View(doctor);
    }

    // Save doctor changes.
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Doctor model)
    {
        if (id != model.DoctorId)
            return BadRequest();

        // Same unique check, but ignore this doctor's own record.
        await ValidateUniqueFieldsAsync(model.DoctorCode, model.RegistrationNumber, id);

        if (!ModelState.IsValid)
            return View(model);

        var existingDoctor =
            await _doctorFacade.GetByIdAsync(id);

        if (existingDoctor == null || !existingDoctor.IsActive)
            return NotFound();

        existingDoctor.DoctorCode = model.DoctorCode;

        existingDoctor.FullName = model.FullName;
        existingDoctor.RegistrationNumber = model.RegistrationNumber;
        existingDoctor.Gender = model.Gender;
        existingDoctor.DateOfBirth = model.DateOfBirth;
        existingDoctor.Phone = model.Phone;
        existingDoctor.Email = model.Email;
        existingDoctor.Qualification = model.Qualification;
        existingDoctor.YearsOfExperience = model.YearsOfExperience;
        existingDoctor.ConsultationFee = model.ConsultationFee;
        existingDoctor.Bio = model.Bio;
        existingDoctor.ProfileImage = model.ProfileImage;
        existingDoctor.UpdatedAt = DateTime.Now;

        await _doctorFacade.UpdateAsync(existingDoctor);

        TempData["SuccessMessage"] =
            "Doctor updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Deactivate a doctor without deleting the database record.
    [HttpPost("Deactivate/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        var doctor = await _doctorFacade.GetByIdAsync(id);

        if (doctor == null)
            return NotFound();

        doctor.IsActive = false;
        doctor.UpdatedAt = DateTime.Now;

        await _doctorFacade.UpdateAsync(doctor);

        TempData["SuccessMessage"] =
            "Doctor deactivated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Add validation errors if DoctorCode or RegistrationNumber is already used
    // by another doctor (active or inactive, because the database index covers both).
    private async Task ValidateUniqueFieldsAsync(
        string? doctorCode,
        string? registrationNumber,
        int? currentDoctorId)
    {
        var doctors = await _doctorFacade.GetAllAsync();
        var others = doctors.Where(d => d.DoctorId != currentDoctorId).ToList();

        if (!string.IsNullOrWhiteSpace(doctorCode) &&
            others.Any(d => string.Equals(d.DoctorCode, doctorCode.Trim(),
                StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(Doctor.DoctorCode),
                "This Doctor Code is already used by another doctor.");
        }

        if (!string.IsNullOrWhiteSpace(registrationNumber) &&
            others.Any(d => string.Equals(d.RegistrationNumber, registrationNumber.Trim(),
                StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(Doctor.RegistrationNumber),
                "This Registration Number is already used by another doctor.");
        }
    }
}
