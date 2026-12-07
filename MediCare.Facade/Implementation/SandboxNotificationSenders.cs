using System.Text;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Fake SMS / email provider for development (no real SMS, no real email, no credentials).
/// Every "sent" message is written to a file in the outbox folder, so you can open it and read it:
///   sms-2026-12-07.log      one line block per SMS
///   email-....eml           one file per email (opens in Outlook / Thunderbird / Notepad)
/// To test retries: an SMS to a number ending with "0000", or an email starting with "fail",
/// is refused like a provider error (HTTP 503).
/// </summary>
public class SandboxOutbox
{
    // One writer at a time (the job and an admin "Send now" can write together).
    private static readonly SemaphoreSlim Gate = new(1, 1);

    // No BOM: an .eml file must start with its first header line.
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

    public string Folder { get; }
    public SandboxNotificationSettings Settings { get; }

    public SandboxOutbox(string folder, SandboxNotificationSettings settings)
    {
        Folder = folder;
        Settings = settings;
    }

    public async Task WriteAsync(string fileName, string text, bool append, CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);

        try
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, fileName);

            if (append)
            {
                await File.AppendAllTextAsync(path, text, Utf8NoBom, cancellationToken);
            }
            else
            {
                await File.WriteAllTextAsync(path, text, Utf8NoBom, cancellationToken);
            }
        }
        finally
        {
            Gate.Release();
        }
    }

    public static string NewMessageId(string prefix) => $"{prefix}-{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..8]}";
}

public class SandboxSmsSender : ISmsSender
{
    private readonly SandboxOutbox _outbox;

    public SandboxSmsSender(SandboxOutbox outbox)
    {
        _outbox = outbox;
    }

    public string ProviderName => "SandboxSMS";

    public async Task<NotificationSendResult> SendAsync(string phone, string text, CancellationToken cancellationToken)
    {
        var suffix = _outbox.Settings.FailPhoneSuffix;

        if (!string.IsNullOrEmpty(suffix) && phone.Trim().EndsWith(suffix, StringComparison.Ordinal))
        {
            return NotificationSendResult.Fail($"HTTP 503 SANDBOX: simulated SMS gateway error (number ends with {suffix}).");
        }

        var id = SandboxOutbox.NewMessageId("SMS");
        var entry = new StringBuilder()
            .AppendLine($"----- {DateTime.Now:yyyy-MM-dd HH:mm:ss}  {id}")
            .AppendLine($"To: {phone}")
            .AppendLine(text)
            .AppendLine()
            .ToString();

        await _outbox.WriteAsync($"sms-{DateTime.Now:yyyy-MM-dd}.log", entry, append: true, cancellationToken);

        return NotificationSendResult.Ok($"HTTP 200 SANDBOX accepted. MessageId={id}. Saved to sms-{DateTime.Now:yyyy-MM-dd}.log");
    }
}

public class SandboxEmailSender : IEmailSender
{
    private readonly SandboxOutbox _outbox;

    public SandboxEmailSender(SandboxOutbox outbox)
    {
        _outbox = outbox;
    }

    public string ProviderName => "SandboxEmail";

    public async Task<NotificationSendResult> SendAsync(string email, string subject, string body, CancellationToken cancellationToken)
    {
        var prefix = _outbox.Settings.FailEmailPrefix;

        if (!string.IsNullOrEmpty(prefix) && email.Trim().StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return NotificationSendResult.Fail($"SMTP 451 SANDBOX: simulated mail server error (address starts with \"{prefix}\").");
        }

        var id = SandboxOutbox.NewMessageId("EMAIL");
        var fileName = $"email-{id}.eml";

        // A simple .eml file (plain text, UTF-8). Header lines must not contain new lines.
        var eml = new StringBuilder()
            .AppendLine("From: MediCare <no-reply@medicare.local>")
            .AppendLine($"To: <{OneLine(email)}>")
            .AppendLine($"Subject: {OneLine(subject)}")
            .AppendLine($"Date: {DateTimeOffset.UtcNow:R}")
            .AppendLine($"Message-ID: <{id}@medicare.local>")
            .AppendLine("X-MediCare-Sandbox: true")
            .AppendLine("MIME-Version: 1.0")
            .AppendLine("Content-Type: text/plain; charset=utf-8")
            .AppendLine()
            .AppendLine(body)
            .ToString();

        await _outbox.WriteAsync(fileName, eml, append: false, cancellationToken);

        return NotificationSendResult.Ok($"250 SANDBOX accepted. MessageId={id}. Saved to {fileName}");
    }

    private static string OneLine(string value) => value.Replace("\r", " ").Replace("\n", " ").Trim();
}
