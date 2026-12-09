using MediCare.Entities;
using MediCare.Facade.Implementation;
using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Infrastructure;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// SMS &amp; Email Notification (FR-53 to FR-55): delivery log with every attempt, templates, test message.
/// URL: /admin/notifications
/// Delivery log: System Administrator and Branch Manager. Templates, test, retry, cancel, run job: System Administrator.
/// </summary>
[Authorize(Roles = AppRoles.NotificationViewer)]
[Route(UrlRewrite.AdminUrl.Notifications)]
public class NotificationController : Controller
{
    private readonly INotificationFacade _notificationFacade;
    private readonly INotificationTemplateFacade _templateFacade;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationSettings _settings;
    private readonly NotificationJobStatus _jobStatus;
    private readonly SandboxOutbox _outbox;

    public NotificationController(INotificationFacade notificationFacade, INotificationTemplateFacade templateFacade,
                                  UserManager<ApplicationUser> userManager, NotificationSettings settings,
                                  NotificationJobStatus jobStatus, SandboxOutbox outbox)
    {
        _notificationFacade = notificationFacade;
        _templateFacade = templateFacade;
        _userManager = userManager;
        _settings = settings;
        _jobStatus = jobStatus;
        _outbox = outbox;
    }

    // GET /admin/notifications?date=2026-12-07&status=Failed&channel=SMS&type=PaymentReceived&q=rahim
    [HttpGet("")]
    public async Task<IActionResult> Index(DateTime? date, string? status, string? channel, string? type, string? q)
    {
        var model = new NotificationListViewModel
        {
            Date = date,
            Status = NotificationStatus.All.Contains(status) ? status : null,
            Channel = NotificationChannel.All.Contains(channel) ? channel : null,
            Type = NotificationType.All.Contains(type) ? type : null,
            Search = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            Job = _jobStatus,
            MaxAttempts = _settings.MaxAttempts,
            Enabled = await _notificationFacade.IsEnabledAsync(),
            CanManage = CanManage
        };

        model.Items = await _notificationFacade.SearchAsync(model.Date, model.Status, model.Channel, model.Type, model.Search);
        model.Counts = await _notificationFacade.CountByStatusAsync(DateTime.Today.AddDays(-6));

        return View(model);
    }

    // GET /admin/notifications/15
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        var notification = await _notificationFacade.GetDetailsAsync(id);

        if (notification is null)
        {
            return NotFound();
        }

        return View(new NotificationDetailsViewModel
        {
            Notification = notification,
            Body = _notificationFacade.ReadBody(notification),
            MaxAttempts = _settings.MaxAttempts,
            CanManage = CanManage
        });
    }

    // POST /admin/notifications/15/retry   (send again now: one more attempt)
    [HttpPost("{id:long}/retry")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Retry(long id)
    {
        var result = await _notificationFacade.RetryNowAsync(id, UserId(), Ip(), HttpContext.RequestAborted);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /admin/notifications/15/cancel
    [HttpPost("{id:long}/cancel")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(long id)
    {
        var result = await _notificationFacade.CancelAsync(id, UserId(), Ip());
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /admin/notifications/run   (run the background job now, no need to wait 30 seconds)
    [HttpPost("run")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunNow()
    {
        var result = await _notificationFacade.RunJobAsync(HttpContext.RequestAborted);
        _jobStatus.Success(result.ToString(), result.Sent, result.Retrying + result.Failed);
        TempData["SuccessMessage"] = "Job finished: " + result;
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Templates ----------------

    // GET /admin/notifications/templates
    [HttpGet("templates")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    public async Task<IActionResult> Templates()
    {
        // Adds a default template that was deleted from the table by hand.
        await _templateFacade.EnsureDefaultsAsync();
        return View(await _templateFacade.GetAllOrderedAsync());
    }

    // GET /admin/notifications/templates/3
    [HttpGet("templates/{id:int}")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    public async Task<IActionResult> EditTemplate(int id)
    {
        var template = await _templateFacade.GetByIdAsync(id);

        if (template is null)
        {
            return NotFound();
        }

        return View(new NotificationTemplateEditViewModel
        {
            Template = template,
            Subject = template.Subject,
            Body = template.Body,
            IsActive = template.IsActive,
            Preview = _templateFacade.Preview(template.Subject, template.Body),
            HasDefault = NotificationDefaultTemplates.Find(template.TemplateCode) is not null
        });
    }

    // POST /admin/notifications/templates/3   (button "Preview" or "Save")
    [HttpPost("templates/{id:int}")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTemplate(int id, string? subject, string? body, bool isActive, string? submit)
    {
        var template = await _templateFacade.GetByIdAsync(id);

        if (template is null)
        {
            return NotFound();
        }

        if (submit == "save")
        {
            var result = await _templateFacade.SaveAsync(id, subject, body, isActive, UserId(), Ip());

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction(nameof(EditTemplate), new { id });
            }

            TempData["ErrorMessage"] = result.Message;
        }

        return View(new NotificationTemplateEditViewModel
        {
            Template = template,
            Subject = subject,
            Body = body ?? string.Empty,
            IsActive = isActive,
            Preview = _templateFacade.Preview(subject, body),
            HasDefault = NotificationDefaultTemplates.Find(template.TemplateCode) is not null
        });
    }

    // POST /admin/notifications/templates/3/reset
    [HttpPost("templates/{id:int}/reset")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetTemplate(int id)
    {
        var result = await _templateFacade.ResetToDefaultAsync(id, UserId(), Ip());
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(EditTemplate), new { id });
    }

    // ---------------- Test message ----------------

    // GET /admin/notifications/test
    [HttpGet("test")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    public async Task<IActionResult> Test()
    {
        return View(await TestModelAsync(new NotificationTestViewModel()));
    }

    // POST /admin/notifications/test
    [HttpPost("test")]
    [Authorize(Roles = AppRoles.NotificationAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Test(NotificationTestViewModel input)
    {
        var result = await _notificationFacade.SendTestAsync(input.Channel, input.Recipient ?? "", input.TemplateCode,
                                                             UserId(), Ip(), HttpContext.RequestAborted);

        if (result.NotificationId.HasValue)
        {
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = "Test message: " + result.Message;
            return RedirectToAction(nameof(Details), new { id = result.NotificationId.Value });
        }

        TempData["ErrorMessage"] = result.Message;
        return View(await TestModelAsync(input));
    }

    // ---------------- Helpers ----------------

    private bool CanManage => User.IsInRole(AppRoles.SystemAdministrator);

    private string UserId() => _userManager.GetUserId(User)!;

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private async Task<NotificationTestViewModel> TestModelAsync(NotificationTestViewModel model)
    {
        model.Channel = NotificationChannel.All.Contains(model.Channel) ? model.Channel : NotificationChannel.Sms;
        model.Templates = await _templateFacade.GetAllOrderedAsync();
        model.FailPhoneSuffix = _settings.Sandbox.FailPhoneSuffix;
        model.FailEmailPrefix = _settings.Sandbox.FailEmailPrefix;
        model.OutboxFolder = _outbox.Folder;
        return model;
    }
}
