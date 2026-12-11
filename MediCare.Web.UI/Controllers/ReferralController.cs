using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Referral (Task 17, FR-35).
/// URL: /staff/referrals
///   Doctor         - refer a patient from a consultation; "Received" (to me / my departments) and "Sent" lists;
///                    accept / decline / complete; read the patient's records while the referral gives access.
///   Admin          - everything, all branches.
///   Branch Manager - list + details of their branches only, read-only, no clinical text or records.
/// </summary>
[Authorize(Roles = AppRoles.ReferralViewer)]
[Route(UrlRewrite.StaffUrl.Referrals)]
public class ReferralController : Controller
{
    private readonly IReferralFacade _referralFacade;
    private readonly ISystemSettingFacade _settings;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReferralController(
        IReferralFacade referralFacade,
        ISystemSettingFacade settings,
        UserManager<ApplicationUser> userManager)
    {
        _referralFacade = referralFacade;
        _settings = settings;
        _userManager = userManager;
    }

    // GET /staff/referrals?tab=received&status=Pending&search=karim
    [HttpGet("")]
    public async Task<IActionResult> Index(string? tab, string? status, string? search)
    {
        var viewer = await ViewerAsync();
        var canSeeAll = viewer.IsAdmin || viewer.IsBranchManager;

        var model = new ReferralListViewModel
        {
            ShowDoctorTabs = viewer.IsDoctor,
            ShowAllTab = canSeeAll,
            Status = ReferralStatus.All.Contains(status) ? status : null,
            Search = search?.Trim(),
            IsBranchScoped = viewer.IsBranchManager && !viewer.IsAdmin,
            HasNoBranch = viewer.IsBranchManager && !viewer.IsAdmin && viewer.BranchIds.Count == 0
        };

        // Default tab: a doctor starts on "Received", Admin / Branch Manager on "All".
        model.Tab = tab switch
        {
            ReferralListViewModel.TabSent when viewer.IsDoctor => ReferralListViewModel.TabSent,
            ReferralListViewModel.TabReceived when viewer.IsDoctor => ReferralListViewModel.TabReceived,
            ReferralListViewModel.TabAll when canSeeAll => ReferralListViewModel.TabAll,
            _ => viewer.IsDoctor ? ReferralListViewModel.TabReceived : ReferralListViewModel.TabAll
        };

        // A Doctor login that is not linked to a Doctor record and is not Admin / Branch Manager sees nothing.
        if (!viewer.IsDoctor && !canSeeAll)
        {
            TempData["ErrorMessage"] = "Your login is not linked to a doctor record. Ask the administrator.";
        }

        model.Items = model.Tab switch
        {
            ReferralListViewModel.TabSent => await _referralFacade.GetSentAsync(viewer, model.Status),
            ReferralListViewModel.TabAll => await _referralFacade.SearchAsync(viewer, model.Status, model.Search),
            _ => await _referralFacade.GetReceivedAsync(viewer, model.Status)
        };

        model.PendingCount = await _referralFacade.CountPendingAsync(viewer);

        return View(model);
    }

    // GET /staff/referrals/create?consultationId=12
    [HttpGet("create")]
    [Authorize(Roles = AppRoles.ReferralWriter)]
    public async Task<IActionResult> Create(long consultationId)
    {
        var model = new ReferralCreateViewModel { ConsultationId = consultationId };
        var error = await FillCreateAsync(model, await ViewerAsync());

        if (error is not null)
        {
            TempData["ErrorMessage"] = error;
            return RedirectToAction("Details", "Consultation", new { id = consultationId });
        }

        return View(model);
    }

    // POST /staff/referrals/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ReferralWriter)]
    public async Task<IActionResult> Create(ReferralCreateViewModel model)
    {
        var viewer = await ViewerAsync();

        if (ModelState.IsValid)
        {
            var result = await _referralFacade.CreateAsync(new ReferralCreateInput
            {
                ConsultationId = model.ConsultationId,
                ToBranchDepartmentId = model.ToBranchDepartmentId!.Value,
                ToAssignmentId = model.ToAssignmentId,
                Reason = model.Reason,
                ClinicalSummary = model.ClinicalSummary
            }, viewer);

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Details", "Consultation", new { id = model.ConsultationId });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        var error = await FillCreateAsync(model, viewer);

        if (error is not null)
        {
            TempData["ErrorMessage"] = error;
            return RedirectToAction("Details", "Consultation", new { id = model.ConsultationId });
        }

        return View(model);
    }

    // GET /staff/referrals/5
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        var viewer = await ViewerAsync();
        var view = await _referralFacade.GetViewAsync(id, viewer);

        if (view is null) return NotFound();

        return View(new ReferralDetailsViewModel
        {
            View = view,
            History = await _referralFacade.GetHistoryAsync(id),
            ShowClinical = viewer.IsAdmin || viewer.IsDoctor
        });
    }

    // GET /staff/referrals/5/records  (time-limited: only while the referral is open and not expired)
    [HttpGet("{id:long}/records")]
    [Authorize(Roles = AppRoles.ReferralWriter)]
    public async Task<IActionResult> Records(long id)
    {
        var viewer = await ViewerAsync();
        var records = await _referralFacade.GetRecordsAsync(id, viewer,
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());

        if (records is null)
        {
            var view = await _referralFacade.GetViewAsync(id, viewer);
            if (view is null) return NotFound();

            TempData["ErrorMessage"] = view.AccessActive
                ? "Only the referred doctor can open the patient's records."
                : "Record access for this referral has ended (" + view.DisplayStatus + ").";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(records);
    }

    // POST /staff/referrals/5/accept
    [HttpPost("{id:long}/accept")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ReferralWriter)]
    public async Task<IActionResult> Accept(long id)
    {
        return Back(await _referralFacade.AcceptAsync(id, await ViewerAsync()), id);
    }

    // POST /staff/referrals/5/decline
    [HttpPost("{id:long}/decline")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ReferralWriter)]
    public async Task<IActionResult> Decline(long id, string? reason)
    {
        return Back(await _referralFacade.DeclineAsync(id, reason ?? "", await ViewerAsync(),
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString()), id);
    }

    // POST /staff/referrals/5/complete
    [HttpPost("{id:long}/complete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ReferralWriter)]
    public async Task<IActionResult> Complete(long id)
    {
        return Back(await _referralFacade.CompleteAsync(id, await ViewerAsync()), id);
    }

    // POST /staff/referrals/5/cancel
    [HttpPost("{id:long}/cancel")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ReferralWriter)]
    public async Task<IActionResult> Cancel(long id, string? reason)
    {
        return Back(await _referralFacade.CancelAsync(id, reason, await ViewerAsync(),
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString()), id);
    }

    // ---------------- helpers ----------------

    private string UserId() => _userManager.GetUserId(User)!;

    private Task<ReferralViewer> ViewerAsync()
        => _referralFacade.GetViewerAsync(UserId(), User.IsInRole(AppRoles.SystemAdministrator), User.IsInRole(AppRoles.BranchManager));

    // Fills the read-only part of the form. Returns an error when the referral cannot be made from this consultation.
    private async Task<string?> FillCreateAsync(ReferralCreateViewModel model, ReferralViewer viewer)
    {
        var consultation = await _referralFacade.GetConsultationAsync(model.ConsultationId);

        if (consultation is null) return "Consultation was not found.";

        if (!viewer.IsAdmin && (!viewer.IsDoctor || consultation.DoctorId != viewer.DoctorId))
        {
            return "You can refer a patient only from your own consultation.";
        }

        model.PatientName = consultation.Patient?.FullName ?? "";
        model.PatientNo = consultation.Patient?.PatientNo ?? "";
        model.FromDoctorName = consultation.Doctor?.FullName ?? "";
        model.FromDoctorId = consultation.DoctorId;
        model.ConsultationDate = consultation.StartedAt;
        model.AccessDays = Math.Clamp(await _settings.GetIntAsync(SettingKeys.ReferralAccessDays), 1, ReferralRules.MaxAccessDays);
        model.Targets = await _referralFacade.GetTargetsAsync();

        return null;
    }

    private IActionResult Back(ReferralResult result, long id)
    {
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }
}
