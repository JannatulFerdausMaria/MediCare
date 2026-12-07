using MediCare.Facade.Implementation;
using MediCare.Facade.Interface;
using MediCare.Framework;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Registers the SMS &amp; Email notification module (Task 12):
/// settings ("Notifications" section, all optional), the SMS / email provider, and the background job.
/// </summary>
public static class NotificationSetup
{
    public static IServiceCollection AddNotifications(this IServiceCollection services, IConfiguration configuration,
                                                      IWebHostEnvironment environment)
    {
        var settings = (configuration.GetSection(NotificationSettings.SectionName).Get<NotificationSettings>()
                        ?? new NotificationSettings()).Normalize();

        services.AddSingleton(settings);

        // Sandbox provider: writes messages to files. A relative folder is inside the MediCare.Web.UI folder.
        var folder = settings.Sandbox.OutboxFolder;
        if (string.IsNullOrWhiteSpace(folder)) folder = new SandboxNotificationSettings().OutboxFolder;
        if (!Path.IsPathRooted(folder)) folder = Path.Combine(environment.ContentRootPath, folder);

        services.AddSingleton(new SandboxOutbox(Path.GetFullPath(folder), settings.Sandbox));

        // Only the sandbox exists for now. A real SMS gateway / SMTP server is added as a new class here,
        // with its API key / password in User Secrets (never in code or appsettings.json).
        if (!IsSandbox(settings.SmsProvider))
        {
            throw new InvalidOperationException(
                $"Notifications:SmsProvider '{settings.SmsProvider}' is not supported yet. Use \"Sandbox\".");
        }

        if (!IsSandbox(settings.EmailProvider))
        {
            throw new InvalidOperationException(
                $"Notifications:EmailProvider '{settings.EmailProvider}' is not supported yet. Use \"Sandbox\".");
        }

        services.AddSingleton<ISmsSender, SandboxSmsSender>();
        services.AddSingleton<IEmailSender, SandboxEmailSender>();

        services.AddSingleton<NotificationJobStatus>();
        services.AddHostedService<NotificationJobService>();

        return services;
    }

    private static bool IsSandbox(string? provider) =>
        string.IsNullOrWhiteSpace(provider) || provider.Trim().Equals("Sandbox", StringComparison.OrdinalIgnoreCase);

    // Adds the default templates that are missing (never overwrites the admin's text).
    public static async Task SeedNotificationTemplatesAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("NotificationSetup");

        try
        {
            var added = await services.GetRequiredService<INotificationTemplateFacade>().EnsureDefaultsAsync();

            if (added > 0)
            {
                logger.LogInformation("{Count} default notification template(s) added.", added);
            }
        }
        catch (Exception ex)
        {
            // For example the database is not reachable yet. The app still starts; the job tries again later.
            logger.LogError(ex, "Could not add the default notification templates.");
        }
    }
}

/// <summary>
/// What the notification job did last (shown on the Delivery Log page). Kept in memory only.
/// </summary>
public class NotificationJobStatus
{
    private readonly object _lock = new();

    public DateTime StartedAt { get; } = DateTime.Now;
    public DateTime? LastRunAt { get; private set; }
    public string? LastResult { get; private set; }
    public string? LastError { get; private set; }
    public DateTime? LastErrorAt { get; private set; }
    public int TotalSent { get; private set; }
    public int TotalFailedAttempts { get; private set; }

    public void Success(string result, int sent, int failedAttempts)
    {
        lock (_lock)
        {
            LastRunAt = DateTime.Now;
            LastResult = result;
            TotalSent += sent;
            TotalFailedAttempts += failedAttempts;
        }
    }

    public void Error(string message)
    {
        lock (_lock)
        {
            LastRunAt = DateTime.Now;
            LastError = message;
            LastErrorAt = DateTime.Now;
        }
    }
}
