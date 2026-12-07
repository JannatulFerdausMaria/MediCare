using MediCare.Entities;
using MediCare.Facade.Models;
using MediCare.Web.UI.Infrastructure;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Delivery log (Task 12): filters, list, counts and the background job status.
/// </summary>
public class NotificationListViewModel
{
    public DateTime? Date { get; set; }
    public string? Status { get; set; }
    public string? Channel { get; set; }
    public string? Type { get; set; }
    public string? Search { get; set; }

    public List<Notification> Items { get; set; } = new();

    // Status -> count, last 7 days.
    public Dictionary<string, int> Counts { get; set; } = new();

    public NotificationJobStatus Job { get; set; } = null!;
    public int MaxAttempts { get; set; }
    public bool Enabled { get; set; }
    public bool CanManage { get; set; }

    public int Count(string status) => Counts.TryGetValue(status, out var n) ? n : 0;
}

public class NotificationDetailsViewModel
{
    public Notification Notification { get; set; } = null!;
    public string Body { get; set; } = string.Empty;
    public int MaxAttempts { get; set; }
    public bool CanManage { get; set; }
}

public class NotificationTemplateEditViewModel
{
    public NotificationTemplate Template { get; set; } = null!;

    // Form values (may differ from the saved template while editing).
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public NotificationPreview? Preview { get; set; }
    public bool HasDefault { get; set; }
}

public class NotificationTestViewModel
{
    public string Channel { get; set; } = "SMS";
    public string? Recipient { get; set; }
    public string? TemplateCode { get; set; }
    public List<NotificationTemplate> Templates { get; set; } = new();
    public string FailPhoneSuffix { get; set; } = string.Empty;
    public string FailEmailPrefix { get; set; } = string.Empty;
    public string OutboxFolder { get; set; } = string.Empty;
}
