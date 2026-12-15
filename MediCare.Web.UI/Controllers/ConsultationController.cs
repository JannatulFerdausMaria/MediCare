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
/// Consultation (FR-27 to FR-29): open from the queue, vitals, chief complaint, notes,
/// diagnosis, plan, finalize, and versioned amendment after finalize.
/// URL: /staff/consultations
/// Doctor / Admin write notes. Nurse records vitals and reads.
/// Task 22 (FR-03): staff with branches (UserBranch) see only consultations of their branches.
/// </summary>
[Authorize(Roles = AppRoles.ClinicalTeam)]
[BranchGuard(BranchRecord.Consultation)]
[BranchGuard(BranchRecord.QueueToken, "queueTokenId")]
[Route(UrlRewrite.StaffUrl.Consultations)]
public class ConsultationController : Controller
{
    private readonly IConsultationFacade _consultationFacade;
    private readonly IPrescriptionFacade _prescriptionFacade;
    private readonly IAiAssistantFacade _aiFacade;
    private readonly IReferralFacade _referralFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public ConsultationController(
        IConsultationFacade consultationFacade,
        IPrescriptionFacade prescriptionFacade,
        IAiAssistantFacade aiFacade,
        IReferralFacade referralFacade,
        UserManager<ApplicationUser> userManager)
    {
        _consultationFacade = consultationFacade;
        _prescriptionFacade = prescriptionFacade;
        _aiFacade = aiFacade;
        _referralFacade = referralFacade;
        _userManager = userManager;
    }

    // GET /staff/consultations?date=2026-12-05&status=InProgress
    [HttpGet("")]
    public async Task<IActionResult> Index(DateTime? date, string? status, bool all = false)
    {
        var model = new ConsultationListViewModel
        {
            Date = all ? null : (date ?? DateTime.Today),
            Status = ConsultationStatus.All.Contains(status) ? status : null
        };

        model.Items = await _consultationFacade.SearchAsync(model.Date, model.Status, await OwnDoctorFilterAsync());
        model.Items = await HttpContext.FilterByBranchAsync(BranchRecord.Consultation, model.Items, c => c.ConsultationId);
        return View(model);
    }

    // POST /staff/consultations/open  (from the queue screen)
    [HttpPost("open")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(long queueTokenId, int? assignmentId)
    {
        var result = await _consultationFacade.OpenFromTokenAsync(queueTokenId, UserId());

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction("Index", "Queue", new { assignmentId });
        }

        if (result.Message is not null) TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.Consultation!.ConsultationId });
    }

    // GET /staff/consultations/12
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        var details = await _consultationFacade.GetDetailsAsync(id);

        if (details is null || !await CanSeeAsync(details.Consultation))
        {
            return NotFound();
        }

        return View(new ConsultationScreenViewModel
        {
            Details = details,
            CanWrite = CanWrite(),
            PreviousVisitCount = (await _consultationFacade.GetPatientHistoryAsync(details.Consultation.PatientId))?
                .Visits.Count(v => v.Consultation.ConsultationId != id) ?? 0,
            Prescriptions = await _prescriptionFacade.GetForConsultationAsync(id),
            Allergies = await _prescriptionFacade.GetKnownAllergiesAsync(details.Consultation.PatientId),
            Ai = await AiCardAsync(id, details.Consultation.Status),
            Referrals = await _referralFacade.GetForConsultationAsync(id,
                await _referralFacade.GetViewerAsync(UserId(), User.IsInRole(AppRoles.SystemAdministrator), false))
        });
    }

    // POST /staff/consultations/12/notes
    [HttpPost("{id:long}/notes")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> SaveNotes(long id, Dictionary<string, string?> notes, DateTime? followUpDate, bool finalize = false)
    {
        if (!await CanUseAsync(id)) return NotFound();

        // Only the four known note types are taken from the form.
        var clean = ClinicalNoteType.All.ToDictionary(t => t, t => notes.TryGetValue(t, out var v) ? v : null);

        var result = await _consultationFacade.SaveDraftAsync(id, clean, followUpDate, UserId());

        if (result.Success && finalize)
        {
            result = await _consultationFacade.FinalizeAsync(id, UserId());
        }

        return Back(result, id);
    }

    // POST /staff/consultations/12/vitals
    [HttpPost("{id:long}/vitals")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVitals(long id, VitalFormModel vitals)
    {
        if (!await CanUseAsync(id)) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Vitals must be numbers (BP like 120/80).";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _consultationFacade.AddVitalsAsync(id, new VitalInput
        {
            BloodPressure = vitals.BloodPressure,
            Pulse = vitals.Pulse,
            Temperature = vitals.Temperature,
            SpO2 = vitals.SpO2,
            Weight = vitals.Weight,
            Height = vitals.Height
        }, UserId());

        return Back(result, id);
    }

    // POST /staff/consultations/12/finalize
    [HttpPost("{id:long}/finalize")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> Finalize(long id)
    {
        if (!await CanUseAsync(id)) return NotFound();

        return Back(await _consultationFacade.FinalizeAsync(id, UserId()), id);
    }

    // GET /staff/consultations/12/amend/Diagnosis
    [HttpGet("{id:long}/amend/{noteType}")]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> Amend(long id, string noteType)
    {
        var details = await _consultationFacade.GetDetailsAsync(id);

        if (details is null || !ClinicalNoteType.All.Contains(noteType) || !await CanSeeAsync(details.Consultation))
        {
            return NotFound();
        }

        if (details.Consultation.Status != ConsultationStatus.Completed)
        {
            TempData["ErrorMessage"] = "This consultation is not finalized yet. Change the draft directly.";
            return RedirectToAction(nameof(Details), new { id });
        }

        details.Current.TryGetValue(noteType, out var current);

        return View(new AmendNoteViewModel
        {
            ConsultationId = id,
            NoteType = noteType,
            BaseNoteId = current?.ClinicalNoteId,
            CurrentContent = current?.Content,
            CurrentVersion = current?.VersionNumber ?? 0,
            NewContent = current?.Content ?? "",
            PatientName = details.Consultation.Patient?.FullName ?? "",
            ConsultationDate = details.Consultation.StartedAt
        });
    }

    // POST /staff/consultations/12/amend/Diagnosis
    [HttpPost("{id:long}/amend/{noteType}")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ClinicalWriter)]
    public async Task<IActionResult> Amend(long id, string noteType, AmendNoteViewModel model)
    {
        if (!await CanUseAsync(id)) return NotFound();

        model.ConsultationId = id;
        model.NoteType = noteType;

        if (ModelState.IsValid)
        {
            var result = await _consultationFacade.AmendAsync(id, noteType, model.BaseNoteId, model.NewContent, model.Reason,
                UserId(), HttpContext.Connection.RemoteIpAddress?.ToString());

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        // Reload the read-only part of the form.
        var details = await _consultationFacade.GetDetailsAsync(id);

        if (details is null) return NotFound();

        details.Current.TryGetValue(noteType, out var current);
        model.BaseNoteId = current?.ClinicalNoteId;
        ModelState.Remove(nameof(model.BaseNoteId));   // hidden field must carry the latest version, not the posted one
        model.CurrentContent = current?.Content;
        model.CurrentVersion = current?.VersionNumber ?? 0;
        model.PatientName = details.Consultation.Patient?.FullName ?? "";
        model.ConsultationDate = details.Consultation.StartedAt;

        return View(model);
    }

    // ---------------- helpers ----------------

    // MediCare AI Assistant card (Task 16): only for Doctor / Admin, only when the doctor AI is on.
    private async Task<AiConsultationCardViewModel?> AiCardAsync(long consultationId, string status)
    {
        if (!CanWrite()) return null;

        var aiStatus = await _aiFacade.GetStatusAsync(AiAudience.Doctor, UserId());
        if (!aiStatus.Enabled) return null;

        return new AiConsultationCardViewModel
        {
            ConsultationId = consultationId,
            Status = aiStatus,
            CanDraft = status == ConsultationStatus.InProgress,
            Drafts = (await _aiFacade.GetDraftsAsync(consultationId)).Take(5).ToList()
        };
    }

    private string UserId() => _userManager.GetUserId(User)!;

    private bool CanWrite() => User.IsInRole(AppRoles.SystemAdministrator) || User.IsInRole(AppRoles.Doctor);

    // A login that is only a Doctor (not Admin / Nurse) AND is linked to a Doctor record sees only own consultations.
    // Same rule as the queue screen (Task 7).
    private async Task<string?> OwnDoctorFilterAsync()
    {
        var isDoctorOnly = User.IsInRole(AppRoles.Doctor) &&
                           !User.IsInRole(AppRoles.SystemAdministrator) &&
                           !User.IsInRole(AppRoles.Nurse);

        if (!isDoctorOnly) return null;

        var userId = UserId();
        return await _consultationFacade.IsLinkedDoctorAsync(userId) ? userId : null;
    }

    private async Task<bool> CanSeeAsync(Consultation consultation)
    {
        var own = await OwnDoctorFilterAsync();

        if (own is null) return true;

        var doctorUserId = consultation.Doctor?.UserId;
        return doctorUserId == own;
    }

    private async Task<bool> CanUseAsync(long id)
    {
        var own = await OwnDoctorFilterAsync();

        if (own is null) return true;

        var details = await _consultationFacade.GetDetailsAsync(id);
        return details is not null && details.Consultation.Doctor?.UserId == own;
    }

    private IActionResult Back(ConsultationResult result, long id)
    {
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }
}
