using System.Security.Claims;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Patient Management (Task 23, Must). URL: /staff/patients
///   - All staff: search patients and open a patient's profile.
///   - Front desk (Admin, Branch Manager, Receptionist): register a patient, edit contact / personal details.
///     Before saving, other records that may be the same person are shown (duplicate check).
///   - Admin and Branch Manager: duplicate list, merge two records into one, activate / deactivate.
/// Patients are hospital-wide (one patient can visit any branch). Visits on a profile follow
/// the user's branches (Task 22). Every change is in the Audit Log.
/// </summary>
[Authorize(Roles = AppRoles.PatientViewer)]
[Route(UrlRewrite.StaffUrl.Patients)]
public class PatientManagementController : Controller
{
    private readonly IPatientManagementFacade _facade;
    private readonly IAuditLogFacade _audit;

    public PatientManagementController(IPatientManagementFacade facade, IAuditLogFacade audit)
    {
        _facade = facade;
        _audit = audit;
    }

    // GET /staff/patients?Q=rahim&Status=active
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] PatientFilter? filter)
    {
        return View(await _facade.SearchAsync(filter));
    }

    // GET /staff/patients/15
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var profile = await _facade.GetProfileAsync(id, await this.BranchScopeAsync());
        if (profile is null) return NotFound();

        return View(profile);
    }

    // ---------------- Register ----------------

    // GET /staff/patients/register?phone=017...&name=...
    [HttpGet("register")]
    [Authorize(Roles = AppRoles.PatientEditor)]
    public IActionResult Register(string? phone, string? name)
    {
        return View("Form", new PatientFormViewModel { Phone = phone?.Trim() ?? "", FullName = name?.Trim() ?? "" });
    }

    // POST /staff/patients/register
    [HttpPost("register")]
    [Authorize(Roles = AppRoles.PatientEditor)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(PatientFormViewModel model)
    {
        model.PatientId = 0;
        var input = model.ToInput();

        AddError(_facade.Validate(input));
        if (!ModelState.IsValid) return View("Form", model);

        // Duplicate check: show the records that may be the same person, save only after a tick.
        if (!model.ConfirmNotDuplicate)
        {
            model.Matches = await _facade.FindMatchesAsync(input, null);
            if (model.Matches.Count > 0)
            {
                ModelState.AddModelError(string.Empty,
                    "This patient may already be registered. Open the existing record below, " +
                    "or tick \"This is a different person\" and save again.");
                return View("Form", model);
            }
        }

        var result = await _facade.RegisterAsync(input);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        var patient = result.Patient!;
        await AuditAsync(PatientAudit.Registered, patient.PatientId, new
        {
            patient.PatientNo,
            patient.FullName,
            patient.Phone,
            DuplicateWarningIgnored = model.ConfirmNotDuplicate
        });

        TempData["SuccessMessage"] = $"Patient {patient.FullName} ({patient.PatientNo}) registered.";
        return RedirectToAction(nameof(Details), new { id = patient.PatientId });
    }

    // ---------------- Edit ----------------

    // GET /staff/patients/15/edit
    [HttpGet("{id:int}/edit")]
    [Authorize(Roles = AppRoles.PatientEditor)]
    public async Task<IActionResult> Edit(int id)
    {
        var patient = await _facade.GetAsync(id);
        if (patient is null) return NotFound();

        if (!patient.IsActive)
        {
            TempData["ErrorMessage"] = "This patient record is inactive and cannot be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View("Form", PatientFormViewModel.From(patient));
    }

    // POST /staff/patients/15/edit
    [HttpPost("{id:int}/edit")]
    [Authorize(Roles = AppRoles.PatientEditor)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PatientFormViewModel model)
    {
        var patient = await _facade.GetAsync(id);
        if (patient is null) return NotFound();

        model.PatientId = id;
        model.PatientNo = patient.PatientNo;
        model.HasLogin = patient.UserId != null;

        var input = model.ToInput();
        AddError(_facade.Validate(input));
        if (!ModelState.IsValid) return View("Form", model);

        // Duplicate check only when a field used for matching was changed.
        var matchFieldsChanged =
            !string.Equals(patient.FullName, input.FullName.Trim(), StringComparison.Ordinal) ||
            !string.Equals(patient.Phone, input.Phone.Trim(), StringComparison.Ordinal) ||
            !string.Equals(patient.Email ?? "", input.Email?.Trim() ?? "", StringComparison.OrdinalIgnoreCase) ||
            patient.DateOfBirth?.Date != input.DateOfBirth?.Date;

        if (matchFieldsChanged && !model.ConfirmNotDuplicate)
        {
            model.Matches = await _facade.FindMatchesAsync(input, id);
            if (model.Matches.Count > 0)
            {
                ModelState.AddModelError(string.Empty,
                    "With these details the patient looks like another record (below). If it is the same person, " +
                    "merge the two records instead. Otherwise tick \"This is a different person\" and save again.");
                return View("Form", model);
            }
        }

        var result = await _facade.UpdateAsync(id, input, FromBase64(model.RowVersion));
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        if (result.Changes.Count > 0)
        {
            await AuditAsync(PatientAudit.DetailsChanged, id, new
            {
                patient.PatientNo,
                ChangedFields = result.Changes.Keys,
                DuplicateWarningIgnored = model.ConfirmNotDuplicate
            });
            TempData["SuccessMessage"] = "Patient details saved.";
        }
        else
        {
            TempData["SuccessMessage"] = "Nothing was changed.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- Activate / deactivate ----------------

    // POST /staff/patients/15/status
    [HttpPost("{id:int}/status")]
    [Authorize(Roles = AppRoles.PatientMerger)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, bool active, string? rowVersion)
    {
        var result = await _facade.SetActiveAsync(id, active, FromBase64(rowVersion));
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        await AuditAsync(active ? PatientAudit.Activated : PatientAudit.Deactivated, id, new { result.Patient!.PatientNo });
        TempData["SuccessMessage"] = active ? "Patient record activated." : "Patient record deactivated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- Duplicates and merge ----------------

    // GET /staff/patients/duplicates?level=Strong
    [HttpGet("duplicates")]
    [Authorize(Roles = AppRoles.PatientMerger)]
    public async Task<IActionResult> Duplicates(string? level)
    {
        return View(await _facade.FindDuplicatePairsAsync(level));
    }

    // GET /staff/patients/merge?keepId=10&duplicateId=25   (or &duplicateNo=PAT...)
    [HttpGet("merge")]
    [Authorize(Roles = AppRoles.PatientMerger)]
    public async Task<IActionResult> Merge(int keepId, int? duplicateId, string? duplicateNo)
    {
        if (!duplicateId.HasValue && !string.IsNullOrWhiteSpace(duplicateNo))
        {
            var other = await _facade.GetByNoAsync(duplicateNo);
            if (other is null)
            {
                TempData["ErrorMessage"] = $"No patient with Patient No \"{duplicateNo.Trim()}\".";
                return RedirectToAction(nameof(Details), new { id = keepId });
            }
            duplicateId = other.PatientId;
        }

        if (!duplicateId.HasValue) return RedirectToAction(nameof(Details), new { id = keepId });

        var preview = await _facade.GetMergePreviewAsync(keepId, duplicateId.Value);
        if (preview is null) return NotFound();

        return View(new PatientMergeViewModel
        {
            Preview = preview,
            KeepRowVersion = Convert.ToBase64String(preview.Keep.RowVersion ?? Array.Empty<byte>()),
            DuplicateRowVersion = Convert.ToBase64String(preview.Duplicate.RowVersion ?? Array.Empty<byte>())
        });
    }

    // POST /staff/patients/merge
    [HttpPost("merge")]
    [Authorize(Roles = AppRoles.PatientMerger)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Merge(int keepId, int duplicateId, string? keepRowVersion, string? duplicateRowVersion,
                                           bool confirm)
    {
        if (!confirm)
        {
            TempData["ErrorMessage"] = "Tick the box to confirm that both records are the same person.";
            return RedirectToAction(nameof(Merge), new { keepId, duplicateId });
        }

        var result = await _facade.MergeAsync(keepId, duplicateId, FromBase64(keepRowVersion), FromBase64(duplicateRowVersion));
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Merge), new { keepId, duplicateId });
        }

        // One row on each record, so both profiles show the merge in the audit log.
        await AuditAsync(PatientAudit.Merged, keepId, new
        {
            KeptPatientId = keepId,
            KeptPatientNo = result.KeepNo,
            MergedPatientId = duplicateId,
            MergedPatientNo = result.DuplicateNo,
            Moved = result.Moved,
            FilledFields = result.FilledFields.Select(f => f.Field),
            result.MovedLogin
        });
        await AuditAsync(PatientAudit.MergedInto, duplicateId, new
        {
            KeptPatientId = keepId,
            KeptPatientNo = result.KeepNo,
            MergedPatientNo = result.DuplicateNo
        });

        TempData["SuccessMessage"] =
            $"{result.DuplicateNo} merged into {result.KeepNo}. {result.Moved.Total} record(s) moved" +
            (result.MovedLogin ? ", the patient's login now opens this record" : "") +
            $". {result.DuplicateNo} is now inactive.";

        return RedirectToAction(nameof(Details), new { id = keepId });
    }

    // ---------------- helpers ----------------

    private void AddError(string? error)
    {
        if (error != null) ModelState.AddModelError(string.Empty, error);
    }

    private static byte[] FromBase64(string? value)
    {
        if (string.IsNullOrEmpty(value)) return Array.Empty<byte>();

        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            return Array.Empty<byte>();   // will fail the RowVersion check
        }
    }

    private string? Me() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task AuditAsync(string action, int patientId, object values)
    {
        try
        {
            await _audit.LogAsync(Me(), action, PatientAudit.EntityName, patientId.ToString(), values,
                HttpAuditUserProvider.IpOf(HttpContext), HttpAuditUserProvider.UserAgentOf(HttpContext));
        }
        catch (Exception)
        {
            // The audit row is lost, the change is kept.
        }
    }
}
