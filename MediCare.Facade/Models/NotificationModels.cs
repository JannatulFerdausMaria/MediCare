using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MediCare.Facade.Models;

/// <summary>
/// What a provider (SMS gateway / email service) answered for one attempt.
/// </summary>
public class NotificationSendResult
{
    public bool Success { get; private set; }

    // Saved in NotificationDelivery.ProviderResponse (message id, or the error).
    public string Response { get; private set; } = string.Empty;

    public static NotificationSendResult Ok(string response) => new() { Success = true, Response = response };
    public static NotificationSendResult Fail(string response) => new() { Success = false, Response = response };
}

/// <summary>
/// Notification.Payload is a small JSON: {"ref":"APPT-H15","body":"Dear Rahim, ..."}.
///  ref  = which event the message is for. The job checks it so one event never gets two messages.
///  body = the final text (template already filled in).
/// </summary>
public static class NotificationPayload
{
    private static readonly JsonSerializerOptions Options = new()
    {
        // Keep Bangla / special characters readable in the database.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly Regex RefPattern = new("^\\{\"ref\":\"([^\"]*)\"", RegexOptions.Compiled);

    // Enough characters to always contain the whole "ref" (refs are short).
    public const int RefReadLength = 120;

    public static string Create(string reference, string body)
        => JsonSerializer.Serialize(new PayloadData { Ref = reference, Body = body }, Options);

    public static string ReadBody(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload)) return string.Empty;

        try
        {
            return JsonSerializer.Deserialize<PayloadData>(payload, Options)?.Body ?? string.Empty;
        }
        catch (JsonException)
        {
            // Not our JSON (for example a row typed by hand): send it as it is.
            return payload;
        }
    }

    public static string? ReadRef(string? payloadStart)
    {
        if (string.IsNullOrEmpty(payloadStart)) return null;
        var match = RefPattern.Match(payloadStart);
        return match.Success ? match.Groups[1].Value : null;
    }

    private class PayloadData
    {
        [System.Text.Json.Serialization.JsonPropertyName("ref")]
        public string Ref { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonPropertyName("body")]
        public string Body { get; set; } = string.Empty;
    }
}

/// <summary>
/// Result of one background job run (scan events + send due messages).
/// </summary>
public class NotificationJobResult
{
    public int Queued { get; set; }
    public int Sent { get; set; }
    public int Retrying { get; set; }
    public int Failed { get; set; }
    public int Recovered { get; set; }
    public bool Disabled { get; set; }

    public bool HasWork => Queued + Sent + Retrying + Failed + Recovered > 0;

    public override string ToString() =>
        Disabled ? "Notifications are switched off (Notifications:Enabled = false)."
                 : $"{Queued} queued, {Sent} sent, {Retrying} will retry, {Failed} failed" +
                   (Recovered > 0 ? $", {Recovered} stuck message(s) recovered" : "") + ".";
}

/// <summary>
/// Result of an admin action (retry, cancel, test, template save).
/// </summary>
public class NotificationActionResult
{
    public bool Success { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public long? NotificationId { get; private set; }

    public static NotificationActionResult Ok(string message, long? id = null) => new() { Success = true, Message = message, NotificationId = id };
    public static NotificationActionResult Fail(string message, long? id = null) => new() { Success = false, Message = message, NotificationId = id };
}

/// <summary>
/// A template filled with sample values (template edit screen).
/// </summary>
public class NotificationPreview
{
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public List<string> UnknownPlaceholders { get; set; } = new();
}
