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
/// Insurance &amp; Claims (Task 18, FR-51).
/// URL: /staff/insurance
///   Policies - a patient's insurance policies: provider, policy no, coverage %, limit, valid from / to.
///   Claims   - made from a finalized invoice (invoice screen → Insurance box), then the insurer's answer
///              (approve / partly approve / reject) and the insurer's payment, which is set against the invoice.
/// Receptionist / Branch Manager / Admin. Branch Manager sees and changes only claims of their branches.
/// </summary>
[Authorize(Roles = AppRoles.InsuranceDesk)]
[Route(UrlRewrite.StaffUrl.Insurance)]
public class InsuranceController : Controller
{
    private readonly IInsuranceClaimFacade _claimFacade;
    private readonly IInsurancePolicyFacade _policyFacade;
    private readonly IPatientFacade _patientFacade;
    private readonly IReportFacade _reportFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public InsuranceController(
        IInsuranceClaimFacade claimFacade,
        IInsurancePolicyFacade policyFacade,
        IPatientFacade patientFacade,
        IReportFacade reportFacade,
        UserManager<ApplicationUser> userManager)
    {
        _claimFacade = claimFacade;
        _policyFacade = policyFacade;
        _patientFacade = patientFacade;
        _reportFacade = reportFacade;
        _userManager = userManager;
    }

    // ================= Claims =================

    // GET /staff/insurance?status=Submitted&q=rahim&from=2026-12-01&to=2026-12-31
    [HttpGet("")]
    public async Task<IActionResult> Index(string? status, string? q, DateTime? from, DateTime? to)
    {
        var viewer = await ViewerAsync();

        var model = new ClaimListViewModel
        {
            Status = ClaimStatus.All.Contains(status) ? status : null,
            Search = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            From = from,
            To = to,
            IsBranchScoped = viewer.IsBranchScoped,
            HasNoBranch = viewer.IsBranchScoped && viewer.BranchIds.Count == 0
        };

        model.Summary = await _claimFacade.SearchAsync(viewer, model.Status, model.Search, from, to);
        return View(model);
    }

    // GET /staff/insurance/export?format=csv&status=..   (same filter as the list)
    [HttpGet("export")]
    public async Task<IActionResult> Export(string format, string? status, string? q, DateTime? from, DateTime? to)
    {
        if (format != ExportFormat.Csv && format != ExportFormat.Pdf) return BadRequest();

        var table = await _claimFacade.ExportTableAsync(await ViewerAsync(), status, q, from, to, format);

        return format == ExportFormat.Csv
            ? File(_reportFacade.ToCsv(table), "text/csv; charset=utf-8", table.FileName + ".csv")
            : File(_reportFacade.ToPdf(table, User.Identity?.Name ?? "user"), "application/pdf", table.FileName + ".pdf");
    }

    // GET /staff/insurance/claims/5
    [HttpGet("claims/{id:long}")]
    public async Task<IActionResult> Claim(long id)
    {
        var details = await _claimFacade.GetDetailsAsync(id, await ViewerAsync());
        if (details is null) return NotFound();

        return View(new ClaimDetailsViewModel { Details = details, SettleKey = PaymentHelper.NewKey() });
    }

    // POST /staff/insurance/claims/create   (from the invoice screen)
    [HttpPost("claims/create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateClaim(long invoiceId, long insurancePolicyId, decimal? amount, string? note)
    {
        var result = await _claimFacade.SubmitAsync(invoiceId, insurancePolicyId, amount, note, await ViewerAsync());

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction("Details", "Invoice", new { id = invoiceId }, "insurance");
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Claim), new { id = result.Id });
    }

    // POST /staff/insurance/claims/5/approve
    [HttpPost("claims/{id:long}/approve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(long id, decimal approvedAmount, string? note)
        => Back(await _claimFacade.ApproveAsync(id, approvedAmount, note, await ViewerAsync()), id);

    // POST /staff/insurance/claims/5/reject
    [HttpPost("claims/{id:long}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(long id, string? reason)
        => Back(await _claimFacade.RejectAsync(id, reason, await ViewerAsync()), id);

    // POST /staff/insurance/claims/5/cancel
    [HttpPost("claims/{id:long}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(long id, string? reason)
        => Back(await _claimFacade.CancelAsync(id, reason, await ViewerAsync()), id);

    // POST /staff/insurance/claims/5/settle   (insurer's money received)
    [HttpPost("claims/{id:long}/settle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Settle(long id, decimal amount, string? reference, string? idempotencyKey)
        => Back(await _claimFacade.SettleAsync(id, amount, reference, idempotencyKey, await ViewerAsync()), id);

    // ================= Policies =================

    // GET /staff/insurance/policies?q=karim&status=Active     or    ?patientId=12&invoiceId=40
    [HttpGet("policies")]
    public async Task<IActionResult> Policies(string? q, string? status, int? patientId, long? invoiceId)
    {
        var model = new PolicyListViewModel
        {
            Search = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            Status = PolicyStatus.All.Contains(status) || status == PolicyStatus.Expired ? status : null,
            InvoiceId = invoiceId
        };

        if (patientId.HasValue)
        {
            model.Patient = await _policyFacade.GetPatientAsync(patientId.Value);
            if (model.Patient is null) return NotFound();

            model.Policies = await _policyFacade.GetForPatientAsync(patientId.Value);
            return View(model);
        }

        model.Policies = await _policyFacade.SearchAsync(model.Search, model.Status);

        if (model.Search is { Length: >= 2 })
        {
            model.Patients = (await _patientFacade.SearchAsync(model.Search)).Take(10).ToList();
        }

        return View(model);
    }

    // GET /staff/insurance/policies/create?patientId=12&invoiceId=40
    [HttpGet("policies/create")]
    public async Task<IActionResult> CreatePolicy(int patientId, long? invoiceId)
    {
        var model = new PolicyFormViewModel
        {
            PatientId = patientId,
            InvoiceId = invoiceId,
            CoveragePercent = await _policyFacade.GetDefaultCoveragePercentAsync()
        };

        var error = await FillAsync(model);
        if (error is not null) return NotFound(error);

        return View("PolicyForm", model);
    }

    // POST /staff/insurance/policies/create
    [HttpPost("policies/create")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CreatePolicy(PolicyFormViewModel model)
    {
        model.InsurancePolicyId = null;
        return SavePolicyAsync(model);
    }

    // GET /staff/insurance/policies/5/edit
    [HttpGet("policies/{id:long}/edit")]
    public async Task<IActionResult> EditPolicy(long id, long? invoiceId)
    {
        var view = await _policyFacade.GetPolicyAsync(id);
        if (view is null) return NotFound();

        var p = view.Policy;
        var model = new PolicyFormViewModel
        {
            InsurancePolicyId = p.InsurancePolicyId,
            PatientId = p.PatientId,
            InvoiceId = invoiceId,
            ProviderName = p.ProviderName,
            PolicyNumber = p.PolicyNumber,
            CoveragePercent = view.CoveragePercent ?? await _policyFacade.GetDefaultCoveragePercentAsync(),
            CoverageLimit = p.CoverageLimit,
            ValidFrom = p.ValidFrom,
            ValidTo = p.ValidTo,
            Notes = view.Notes,
            HasClaims = p.InsuranceClaims.Any()
        };

        await FillAsync(model);
        return View("PolicyForm", model);
    }

    // POST /staff/insurance/policies/5/edit
    [HttpPost("policies/{id:long}/edit")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> EditPolicy(long id, PolicyFormViewModel model)
    {
        model.InsurancePolicyId = id;
        return SavePolicyAsync(model);
    }

    // POST /staff/insurance/policies/5/active?active=false
    [HttpPost("policies/{id:long}/active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(long id, bool active, int patientId)
    {
        var result = await _policyFacade.SetActiveAsync(id, active, Me());

        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Policies), new { patientId });
    }

    // ================= Helpers =================

    private async Task<IActionResult> SavePolicyAsync(PolicyFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e =>
                string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Check the numbers and dates." : e.ErrorMessage).Distinct());
            await FillAsync(model);
            return View("PolicyForm", model);
        }

        // The patient of an existing policy never changes (taken from the saved row).
        if (model.InsurancePolicyId.HasValue)
        {
            var saved = await _policyFacade.GetPolicyAsync(model.InsurancePolicyId.Value);
            if (saved is null) return NotFound();
            model.PatientId = saved.Policy.PatientId;
        }

        var result = await _policyFacade.SaveAsync(new PolicyInput
        {
            InsurancePolicyId = model.InsurancePolicyId,
            PatientId = model.PatientId,
            ProviderName = model.ProviderName,
            PolicyNumber = model.PolicyNumber,
            CoveragePercent = model.CoveragePercent,
            CoverageLimit = model.CoverageLimit,
            ValidFrom = model.ValidFrom,
            ValidTo = model.ValidTo,
            Notes = model.Notes
        }, Me());

        if (!result.Success)
        {
            model.Error = result.Error;
            await FillAsync(model);
            return View("PolicyForm", model);
        }

        TempData["SuccessMessage"] = result.Message;

        // Added from the invoice screen: go back there to make the claim.
        if (model.InvoiceId.HasValue)
        {
            return RedirectToAction("Details", "Invoice", new { id = model.InvoiceId.Value }, "insurance");
        }

        return RedirectToAction(nameof(Policies), new { patientId = model.PatientId });
    }

    private async Task<string?> FillAsync(PolicyFormViewModel model)
    {
        var patient = await _policyFacade.GetPatientAsync(model.PatientId);
        if (patient is null) return "Patient not found.";

        model.PatientName = patient.FullName;
        model.PatientNo = patient.PatientNo;
        model.Providers = await _policyFacade.GetProviderNamesAsync();
        return null;
    }

    private BillingUser Me()
        => BillingHelper.ToBillingUser(User, _userManager.GetUserId(User)!, HttpContext.Connection.RemoteIpAddress?.ToString());

    // Task 22 (FR-03): every desk role is limited to the branches given to it (UserBranch).
    private Task<InsuranceViewer> ViewerAsync()
        => _claimFacade.GetViewerAsync(Me(), User.IsInRole(AppRoles.SystemAdministrator),
                                       User.IsInRole(AppRoles.BranchManager), User.IsInRole(AppRoles.Receptionist))
                       .WithBranchScopeAsync(HttpContext);

    private IActionResult Back(InsuranceResult result, long id)
    {
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Claim), new { id });
    }
}
