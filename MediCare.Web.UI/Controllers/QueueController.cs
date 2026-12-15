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
/// Doctor / Nurse queue screen (FR-23): call next, call out of order, skip, recall, done.
/// URL: /staff/queue
/// Task 22 (FR-03): Branch Manager / Nurse see only the queues of their branches.
/// </summary>
[Authorize(Roles = AppRoles.QueueCaller)]
[BranchGuard(BranchRecord.QueueToken)]
[Route(UrlRewrite.StaffUrl.Queue)]
public class QueueController : Controller
{
    private readonly IQueueTokenFacade _queueFacade;
    private readonly IDoctorBranchDepartmentFacade _assignmentFacade;
    private readonly UserManager<ApplicationUser> _userManager;

    public QueueController(
        IQueueTokenFacade queueFacade,
        IDoctorBranchDepartmentFacade assignmentFacade,
        UserManager<ApplicationUser> userManager)
    {
        _queueFacade = queueFacade;
        _assignmentFacade = assignmentFacade;
        _userManager = userManager;
    }

    // GET /staff/queue?assignmentId=5
    [HttpGet("")]
    public async Task<IActionResult> Index(int? assignmentId)
    {
        var assignments = await QueueHelper.QueueAssignmentListAsync(
            _assignmentFacade, _userManager.GetUserId(User), IsDoctorOnly(), assignmentId,
            await HttpContext.BranchScopeAsync());

        // A doctor with only one assignment goes straight to it.
        if (!assignmentId.HasValue && assignments.Count == 1)
        {
            assignmentId = int.Parse(assignments[0].Value);
            assignments[0].Selected = true;
        }

        var model = new QueueScreenViewModel { AssignmentId = assignmentId };

        if (assignmentId.HasValue)
        {
            var item = assignments.FirstOrDefault(x => x.Value == assignmentId.Value.ToString());

            if (item is null)
            {
                TempData["ErrorMessage"] = "You cannot open this doctor's queue.";
                return RedirectToAction(nameof(Index));
            }

            model.AssignmentName = item.Text;
            model.Board = await _queueFacade.GetBoardAsync(assignmentId.Value, DateTime.Today);
        }

        ViewBag.Assignments = assignments;
        return View(model);
    }

    // POST /staff/queue/call-next
    [HttpPost("call-next")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CallNext(int assignmentId)
    {
        if (!await CanUseAsync(assignmentId)) return Forbid();

        var result = await _queueFacade.CallNextAsync(assignmentId, _userManager.GetUserId(User));
        return Back(result, assignmentId, t => $"Token #{t.TokenNumber} called.");
    }

    // POST /staff/queue/7/call
    [HttpPost("{id:long}/call")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Call(long id, int assignmentId)
    {
        if (!await CanUseAsync(assignmentId)) return Forbid();

        var result = await _queueFacade.CallAsync(id, _userManager.GetUserId(User));
        return Back(result, assignmentId, t => $"Token #{t.TokenNumber} called.");
    }

    // POST /staff/queue/7/skip
    [HttpPost("{id:long}/skip")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Skip(long id, int assignmentId)
    {
        if (!await CanUseAsync(assignmentId)) return Forbid();

        var result = await _queueFacade.SkipAsync(id, _userManager.GetUserId(User));
        return Back(result, assignmentId, t => $"Token #{t.TokenNumber} skipped. Use Recall when the patient comes back.");
    }

    // POST /staff/queue/7/recall
    [HttpPost("{id:long}/recall")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recall(long id, int assignmentId)
    {
        if (!await CanUseAsync(assignmentId)) return Forbid();

        var result = await _queueFacade.RecallAsync(id, _userManager.GetUserId(User));
        return Back(result, assignmentId, t => $"Token #{t.TokenNumber} called again.");
    }

    // POST /staff/queue/7/done
    [HttpPost("{id:long}/done")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Done(long id, int assignmentId)
    {
        if (!await CanUseAsync(assignmentId)) return Forbid();

        var result = await _queueFacade.CompleteAsync(id, _userManager.GetUserId(User));
        return Back(result, assignmentId, t => $"Token #{t.TokenNumber} done.");
    }

    // ---------------- helpers ----------------

    // A user who is a Doctor but not Admin / Branch Manager / Nurse sees only their own queue (when linked).
    private bool IsDoctorOnly()
    {
        return User.IsInRole(AppRoles.Doctor) &&
               !User.IsInRole(AppRoles.SystemAdministrator) &&
               !User.IsInRole(AppRoles.BranchManager) &&
               !User.IsInRole(AppRoles.Nurse);
    }

    private async Task<bool> CanUseAsync(int assignmentId)
    {
        var list = await QueueHelper.QueueAssignmentListAsync(
            _assignmentFacade, _userManager.GetUserId(User), IsDoctorOnly(), null,
            await HttpContext.BranchScopeAsync());

        return list.Any(x => x.Value == assignmentId.ToString());
    }

    private IActionResult Back(QueueResult result, int assignmentId, Func<QueueToken, string> okText)
    {
        if (result.Success) TempData["SuccessMessage"] = okText(result.Token!);
        else TempData["ErrorMessage"] = result.Error;

        return RedirectToAction(nameof(Index), new { assignmentId });
    }
}
