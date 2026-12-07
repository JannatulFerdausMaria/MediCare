using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Specialty list (Cardiology, Pediatrics...) and which doctor has which specialty.
/// Used by the public website "Find a Doctor" filter.
/// URL: /admin/specialties
/// </summary>
[Authorize(Roles = AppRoles.SystemAdministrator)]
[Route(UrlRewrite.AdminUrl.Specialties)]
public class SpecialtyController : Controller
{
    private readonly ISpecialtyFacade _specialtyFacade;
    private readonly IDoctorSpecialtyFacade _doctorSpecialtyFacade;
    private readonly IDoctorFacade _doctorFacade;

    public SpecialtyController(
        ISpecialtyFacade specialtyFacade,
        IDoctorSpecialtyFacade doctorSpecialtyFacade,
        IDoctorFacade doctorFacade)
    {
        _specialtyFacade = specialtyFacade;
        _doctorSpecialtyFacade = doctorSpecialtyFacade;
        _doctorFacade = doctorFacade;
    }

    // GET /admin/specialties
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var links = (await _doctorSpecialtyFacade.GetAllAsync()).ToList();

        var list = (await _specialtyFacade.GetAllAsync())
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.SpecialtyName)
            .Select(s => new SpecialtyListItem
            {
                Specialty = s,
                DoctorCount = links.Count(l => l.SpecialtyId == s.SpecialtyId)
            })
            .ToList();

        return View(list);
    }

    // GET /admin/specialties/create
    [HttpGet("create")]
    public IActionResult Create()
    {
        return View("Form", new SpecialtyFormViewModel());
    }

    // POST /admin/specialties/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecialtyFormViewModel model)
    {
        await CheckDuplicateAsync(model);
        if (!ModelState.IsValid) return View("Form", model);

        await _specialtyFacade.AddAsync(new Specialty
        {
            SpecialtyCode = model.SpecialtyCode.Trim().ToUpperInvariant(),
            SpecialtyName = model.SpecialtyName.Trim(),
            Description = model.Description?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });

        TempData["SuccessMessage"] = "Specialty added.";
        return RedirectToAction(nameof(Index));
    }

    // GET /admin/specialties/3/edit
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var specialty = await _specialtyFacade.GetByIdAsync(id);
        if (specialty is null) return NotFound();

        return View("Form", new SpecialtyFormViewModel
        {
            SpecialtyId = specialty.SpecialtyId,
            SpecialtyCode = specialty.SpecialtyCode,
            SpecialtyName = specialty.SpecialtyName,
            Description = specialty.Description
        });
    }

    // POST /admin/specialties/3/edit
    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SpecialtyFormViewModel model)
    {
        var specialty = await _specialtyFacade.GetByIdAsync(id);
        if (specialty is null) return NotFound();

        model.SpecialtyId = id;
        await CheckDuplicateAsync(model);
        if (!ModelState.IsValid) return View("Form", model);

        specialty.SpecialtyCode = model.SpecialtyCode.Trim().ToUpperInvariant();
        specialty.SpecialtyName = model.SpecialtyName.Trim();
        specialty.Description = model.Description?.Trim();
        await _specialtyFacade.UpdateAsync(specialty);

        TempData["SuccessMessage"] = "Specialty updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST /admin/specialties/3/toggle  (soft activate / deactivate)
    [HttpPost("{id:int}/toggle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var specialty = await _specialtyFacade.GetByIdAsync(id);
        if (specialty is null) return NotFound();

        specialty.IsActive = !specialty.IsActive;
        await _specialtyFacade.UpdateAsync(specialty);

        TempData["SuccessMessage"] = specialty.IsActive
            ? "Specialty activated."
            : "Specialty deactivated. It is hidden from the website.";
        return RedirectToAction(nameof(Index));
    }

    // GET /admin/specialties/doctor/5
    [HttpGet("doctor/{doctorId:int}")]
    public async Task<IActionResult> DoctorSpecialties(int doctorId)
    {
        var doctor = await _doctorFacade.GetByIdAsync(doctorId);
        if (doctor is null) return NotFound();

        var current = (await _doctorSpecialtyFacade.GetAllAsync())
            .Where(x => x.DoctorId == doctorId)
            .ToList();

        var model = new DoctorSpecialtiesViewModel
        {
            Doctor = doctor,
            Specialties = await SpecialtiesForDoctorAsync(current.Select(c => c.SpecialtyId)),
            SelectedIds = current.Select(c => c.SpecialtyId).ToHashSet(),
            PrimaryId = current.FirstOrDefault(c => c.IsPrimary)?.SpecialtyId
        };

        return View(model);
    }

    // POST /admin/specialties/doctor/5
    [HttpPost("doctor/{doctorId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoctorSpecialties(int doctorId, int[] selectedIds, int? primaryId)
    {
        var doctor = await _doctorFacade.GetByIdAsync(doctorId);
        if (doctor is null) return NotFound();

        var validIds = (await _specialtyFacade.GetAllAsync()).Select(s => s.SpecialtyId).ToHashSet();
        var wanted = selectedIds.Where(validIds.Contains).Distinct().ToHashSet();

        // Primary must be one of the ticked ones. If none chosen, the first ticked one.
        if (primaryId is null || !wanted.Contains(primaryId.Value))
        {
            primaryId = wanted.Count > 0 ? wanted.First() : null;
        }

        var current = (await _doctorSpecialtyFacade.GetAllAsync())
            .Where(x => x.DoctorId == doctorId)
            .ToList();

        // Removed (DoctorSpecialty is a link table, no IsActive column).
        foreach (var link in current.Where(c => !wanted.Contains(c.SpecialtyId)))
        {
            await _doctorSpecialtyFacade.DeleteAsync(doctorId, link.SpecialtyId);
        }

        // Kept: update the primary flag.
        foreach (var link in current.Where(c => wanted.Contains(c.SpecialtyId)))
        {
            var isPrimary = link.SpecialtyId == primaryId;
            if (link.IsPrimary != isPrimary)
            {
                link.IsPrimary = isPrimary;
                await _doctorSpecialtyFacade.UpdateAsync(link);
            }
        }

        // New.
        var existingIds = current.Select(c => c.SpecialtyId).ToHashSet();
        foreach (var specialtyId in wanted.Where(id => !existingIds.Contains(id)))
        {
            await _doctorSpecialtyFacade.AddAsync(new DoctorSpecialty
            {
                DoctorId = doctorId,
                SpecialtyId = specialtyId,
                IsPrimary = specialtyId == primaryId,
                AssignedAt = DateTime.UtcNow
            });
        }

        TempData["SuccessMessage"] = $"Specialties of {doctor.FullName} saved.";
        return RedirectToAction("Index", "Doctor");
    }

    // ---------------- helpers ----------------

    // Active specialties, plus inactive ones the doctor already has (so they can be removed).
    private async Task<List<Specialty>> SpecialtiesForDoctorAsync(IEnumerable<int> currentIds)
    {
        var ids = currentIds.ToHashSet();

        return (await _specialtyFacade.GetAllAsync())
            .Where(s => s.IsActive || ids.Contains(s.SpecialtyId))
            .OrderBy(s => s.SpecialtyName)
            .ToList();
    }

    // Code and name are unique in the database. Show a message instead of a crash.
    private async Task CheckDuplicateAsync(SpecialtyFormViewModel model)
    {
        var all = await _specialtyFacade.GetAllAsync();
        var code = model.SpecialtyCode?.Trim() ?? "";
        var name = model.SpecialtyName?.Trim() ?? "";

        if (all.Any(s => s.SpecialtyId != model.SpecialtyId &&
                         string.Equals(s.SpecialtyCode, code, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(model.SpecialtyCode), "This code is already used.");
        }

        if (all.Any(s => s.SpecialtyId != model.SpecialtyId &&
                         string.Equals(s.SpecialtyName, name, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(model.SpecialtyName), "This specialty already exists.");
        }
    }
}
