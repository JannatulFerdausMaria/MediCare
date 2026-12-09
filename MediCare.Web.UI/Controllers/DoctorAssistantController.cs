using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Doctor AI (Task 16, FR-66 to FR-70). URL: /staff/ai-assistant
///  - Draft clinical notes from rough text -> review page -> Approve (maybe after editing) or Reject.
///    Approved text goes into the consultation's DRAFT notes only; the doctor finalizes as before (FR-70).
///  - Patient history summary.
/// Same access rule as the consultation screen: a doctor sees only own consultations.
/// </summary>
[Authorize(Roles = AppRoles.AiDoctor)]
[Route(UrlRewrite.StaffUrl.AiAssistant)]
public class DoctorAssistantController : Controller
{
    private readonly IAiAssistantFacade _aiFacade;
    private readonly IConsultationFacade _consultationFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public DoctorAssistantController(IAiAssistantFacade aiFacade, IConsultationFacade consultationFacade, UserManager<ApplicationUser> userManager)
    {
        _aiFacade = aiFacade;
        _consultationFacade = consultationFacade;
        _userManager = userManager;
    }

    // POST /staff/ai-assistant/12/draft
    [HttpPost("{consultationId:long}/draft")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Draft(long consultationId, string? roughText)
    {
        if (!await CanUseAsync(consultationId)) return NotFound();

        var reply = await _aiFacade.DraftNotesAsync(consultationId, roughText, UserId());

        if (!reply.Success)
        {
            TempData["ErrorMessage"] = reply.Error;
            return RedirectToAction("Details", "Consultation", new { id = consultationId });
        }

        return RedirectToAction(nameof(Review), new { id = reply.LogId });
    }

    // GET /staff/ai-assistant/draft/15
    [HttpGet("draft/{id:long}")]
    public async Task<IActionResult> Review(long id)
    {
        var draft = await _aiFacade.GetDraftAsync(id);
        if (draft is null || !await CanUseAsync(draft.ConsultationId)) return NotFound();

        var details = await _consultationFacade.GetDetailsAsync(draft.ConsultationId);
        if (details is null) return NotFound();

        return View(new AiDraftReviewViewModel
        {
            Draft = draft,
            PatientName = details.Consultation.Patient?.FullName ?? "",
            ConsultationDate = details.Consultation.StartedAt,
            CanDecide = draft.Status == AiApprovalStatus.Pending
                        && details.Consultation.Status == ConsultationStatus.InProgress
                        && draft.UserId == UserId(),
            CurrentNotes = details.Current.ToDictionary(p => p.Key, p => p.Value.Content)
        });
    }

    // POST /staff/ai-assistant/draft/15/approve
    [HttpPost("draft/{id:long}/approve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(long id, Dictionary<string, string?> sections)
    {
        var draft = await _aiFacade.GetDraftAsync(id);
        if (draft is null || !await CanUseAsync(draft.ConsultationId)) return NotFound();

        var result = await _aiFacade.ApproveDraftAsync(id, sections, UserId(), Ip());

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Review), new { id });
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction("Details", "Consultation", new { id = draft.ConsultationId });
    }

    // POST /staff/ai-assistant/draft/15/reject
    [HttpPost("draft/{id:long}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(long id, string? reason)
    {
        var draft = await _aiFacade.GetDraftAsync(id);
        if (draft is null || !await CanUseAsync(draft.ConsultationId)) return NotFound();

        var result = await _aiFacade.RejectDraftAsync(id, reason, UserId(), Ip());
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success ? result.Message : result.Error;

        return result.Success
            ? RedirectToAction("Details", "Consultation", new { id = draft.ConsultationId })
            : RedirectToAction(nameof(Review), new { id });
    }

    // POST /staff/ai-assistant/12/history
    [HttpPost("{consultationId:long}/history")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> History(long consultationId)
    {
        if (!await CanUseAsync(consultationId)) return NotFound();

        var reply = await _aiFacade.SummarizeHistoryAsync(consultationId, UserId());

        if (!reply.Success)
        {
            TempData["ErrorMessage"] = reply.Error;
            return RedirectToAction("Details", "Consultation", new { id = consultationId });
        }

        var details = await _consultationFacade.GetDetailsAsync(consultationId);

        return View(new AiHistoryViewModel
        {
            ConsultationId = consultationId,
            PatientName = details?.Consultation.Patient?.FullName ?? "",
            Reply = reply
        });
    }

    // ---------------- helpers ----------------

    private string UserId() => _userManager.GetUserId(User)!;

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();

    // Same rule as ConsultationController: a login that is only a Doctor and linked to a Doctor record
    // can use only their own consultations.
    private async Task<bool> CanUseAsync(long consultationId)
    {
        var details = await _consultationFacade.GetDetailsAsync(consultationId);
        if (details is null) return false;

        var isDoctorOnly = User.IsInRole(AppRoles.Doctor) &&
                           !User.IsInRole(AppRoles.SystemAdministrator) &&
                           !User.IsInRole(AppRoles.Nurse);

        if (!isDoctorOnly) return true;

        var userId = UserId();
        if (!await _consultationFacade.IsLinkedDoctorAsync(userId)) return true;

        return details.Consultation.Doctor?.UserId == userId;
    }
}
