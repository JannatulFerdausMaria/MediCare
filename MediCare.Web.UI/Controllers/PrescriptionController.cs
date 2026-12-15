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
/// Prescription (FR-31, FR-32): draft from the consultation, add medicines with allergy / duplicate
/// warnings, finalize (locked), print, and revise (old one cancelled with a reason, new draft copy).
/// URL: /staff/prescriptions
/// Doctor / Admin write. Nurse reads and prints.
/// Task 22 (FR-03): staff with branches (UserBranch) see only prescriptions of their branches.
/// </summary>
[Authorize(Roles = AppRoles.ClinicalTeam)]
[BranchGuard(BranchRecord.Prescription)]
[BranchGuard(BranchRecord.Consultation, "consultationId")]
[Route(UrlRewrite.StaffUrl.Prescriptions)]
public class PrescriptionController : Controller
{
    private readonly IPrescriptionFacade _prescriptionFacade;
    private readonly IConsultationFacade _consultationFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public PrescriptionController(
        IPrescriptionFacade prescriptionFacade,
        IConsultationFacade consultationFacade,
        UserManager<ApplicationUser> userManager)
    {
        _prescriptionFacade = prescriptionFacade;
        _consultationFacade = consultationFacade;
        _userManager = userManager;
    }

    // GET /staff/prescriptions?date=2026-12-06&status=Finalized
    [HttpGet("")]
    public async Task<IActionResult> Index(DateTime? date, string? status, bool all = false)
    {
        var model = new PrescriptionListViewModel
        {
            Date = all ? null : (date ?? DateTime.Today),
            Status = PrescriptionStatus.All.Contains(status) ? status : null
        };

        model.Items = await _prescriptionFacade.SearchAsync(model.Date, model.Status, await OwnDoctorFilterAsync());
        model.Items = await HttpContext.FilterByBranchAsync(BranchRecord.Prescription, model.Items, p => p.PrescriptionId);
        return View(model);
    }

    // POST /staff/prescriptions/start  (from the consultation screen)
    [HttpPost("start")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> Start(long consultationId)
    {
        var consultation = await _consultationFacade.GetDetailsAsync(consultationId);

        if (consultation is null || !await IsOwnAsync(consultation.Consultation.Doctor?.UserId))
        {
            return NotFound();
        }

        var result = await _prescriptionFacade.StartAsync(consultationId, UserId());

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction("Details", "Consultation", new { id = consultationId });
        }

        if (result.Message is not null) TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.Prescription!.PrescriptionId });
    }

    // GET /staff/prescriptions/5
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        var model = await ScreenAsync(id);
        return model is null ? NotFound() : View(model);
    }

    // POST /staff/prescriptions/5/items
    [HttpPost("{id:long}/items")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> AddItem(long id, PrescriptionItemForm newItem, bool confirm = false)
    {
        if (!await CanUseAsync(id)) return NotFound();

        if (!ModelState.IsValid)
        {
            return await ShowAgainAsync(id, newItem, "Days and quantity must be numbers.");
        }

        var result = await _prescriptionFacade.AddItemAsync(id, new PrescriptionItemInput
        {
            MedicineName = newItem.MedicineName,
            Strength = newItem.Strength,
            Dose = newItem.Dose,
            Frequency = newItem.Frequency,
            DurationDays = newItem.DurationDays,
            Quantity = newItem.Quantity,
            Instructions = newItem.Instructions
        }, confirm);

        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        // Keep what was typed and show the error / warnings on the same screen.
        return await ShowAgainAsync(id, newItem, result.NeedsConfirm ? null : result.Error, result.Warnings);
    }

    // POST /staff/prescriptions/5/items/9/remove
    [HttpPost("{id:long}/items/{itemId:long}/remove")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> RemoveItem(long id, long itemId)
    {
        if (!await CanUseAsync(id)) return NotFound();

        return Back(await _prescriptionFacade.RemoveItemAsync(id, itemId), id);
    }

    // POST /staff/prescriptions/5/notes
    [HttpPost("{id:long}/notes")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> SaveNotes(long id, string? notes, DateTime? validUntil)
    {
        if (!await CanUseAsync(id)) return NotFound();

        return Back(await _prescriptionFacade.SaveNotesAsync(id, notes, validUntil), id);
    }

    // POST /staff/prescriptions/5/finalize
    [HttpPost("{id:long}/finalize")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> Finalize(long id, bool confirm = false)
    {
        if (!await CanUseAsync(id)) return NotFound();

        var result = await _prescriptionFacade.FinalizeAsync(id, confirm, UserId(), HttpContext.Connection.RemoteIpAddress?.ToString());

        if (result.NeedsConfirm)
        {
            var model = await ScreenAsync(id);
            if (model is null) return NotFound();

            model.FinalizeWarnings = result.Warnings;
            return View(nameof(Details), model);
        }

        return Back(result, id);
    }

    // POST /staff/prescriptions/5/discard
    [HttpPost("{id:long}/discard")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> Discard(long id)
    {
        var details = await _prescriptionFacade.GetDetailsAsync(id);

        if (details is null || !await IsOwnAsync(details.Prescription.Doctor?.UserId)) return NotFound();

        var result = await _prescriptionFacade.DiscardDraftAsync(id, UserId());

        if (!result.Success) return Back(result, id);

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction("Details", "Consultation", new { id = details.Prescription.ConsultationId });
    }

    // GET /staff/prescriptions/5/revise
    [HttpGet("{id:long}/revise")]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> Revise(long id)
    {
        var details = await _prescriptionFacade.GetDetailsAsync(id);

        if (details is null || !await IsOwnAsync(details.Prescription.Doctor?.UserId)) return NotFound();

        if (details.Prescription.Status != PrescriptionStatus.Finalized)
        {
            TempData["ErrorMessage"] = "Only a finalized prescription can be revised.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new PrescriptionReviseViewModel { Details = details });
    }

    // POST /staff/prescriptions/5/revise
    [HttpPost("{id:long}/revise")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> Revise(long id, PrescriptionReviseViewModel model)
    {
        if (!await CanUseAsync(id)) return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _prescriptionFacade.ReviseAsync(id, model.Reason, UserId(), HttpContext.Connection.RemoteIpAddress?.ToString());

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction(nameof(Details), new { id = result.Prescription!.PrescriptionId });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.Details = await _prescriptionFacade.GetDetailsAsync(id);
        return model.Details is null ? NotFound() : View(model);
    }

    // GET /staff/prescriptions/5/print
    [HttpGet("{id:long}/print")]
    public async Task<IActionResult> Print(long id)
    {
        var details = await _prescriptionFacade.GetDetailsAsync(id);

        if (details is null || !await IsOwnAsync(details.Prescription.Doctor?.UserId)) return NotFound();

        if (details.Prescription.Status == PrescriptionStatus.Draft)
        {
            TempData["ErrorMessage"] = "Finalize the prescription before printing.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new PrescriptionPrintViewModel
        {
            Details = details,
            BackUrl = Url.Action(nameof(Details), new { id })!
        });
    }

    // ---------------- helpers ----------------

    private string UserId() => _userManager.GetUserId(User)!;

    private bool CanWrite() => User.IsInRole(AppRoles.SystemAdministrator) || User.IsInRole(AppRoles.Doctor);

    // Same rule as consultations: a login that is only a Doctor and is linked to a Doctor record
    // sees only own prescriptions.
    private async Task<string?> OwnDoctorFilterAsync()
    {
        var isDoctorOnly = User.IsInRole(AppRoles.Doctor) &&
                           !User.IsInRole(AppRoles.SystemAdministrator) &&
                           !User.IsInRole(AppRoles.Nurse);

        if (!isDoctorOnly) return null;

        var userId = UserId();
        return await _consultationFacade.IsLinkedDoctorAsync(userId) ? userId : null;
    }

    private async Task<bool> IsOwnAsync(string? doctorUserId)
    {
        var own = await OwnDoctorFilterAsync();
        return own is null || doctorUserId == own;
    }

    private async Task<bool> CanUseAsync(long id)
    {
        var own = await OwnDoctorFilterAsync();

        if (own is null) return true;

        var details = await _prescriptionFacade.GetDetailsAsync(id);
        return details is not null && details.Prescription.Doctor?.UserId == own;
    }

    private async Task<PrescriptionScreenViewModel?> ScreenAsync(long id)
    {
        var details = await _prescriptionFacade.GetDetailsAsync(id);

        if (details is null || !await IsOwnAsync(details.Prescription.Doctor?.UserId))
        {
            return null;
        }

        return new PrescriptionScreenViewModel { Details = details, CanWrite = CanWrite() };
    }

    private async Task<IActionResult> ShowAgainAsync(long id, PrescriptionItemForm item, string? error, List<string>? warnings = null)
    {
        var model = await ScreenAsync(id);
        if (model is null) return NotFound();

        model.NewItem = item;
        model.Error = error;
        model.ItemWarnings = warnings ?? new List<string>();
        return View(nameof(Details), model);
    }

    private IActionResult Back(PrescriptionResult result, long id)
    {
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }
}
