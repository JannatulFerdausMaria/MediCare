using MediCare.Facade.Interface;
using MediCare.Framework;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Background job for notifications (Task 12). Runs every JobIntervalSeconds (default 30 seconds):
///  1. turns new events (booking, reschedule, cancel, reminder, payment, refund, follow-up) into queued messages,
///  2. sends the messages that are due, 3. retries failed ones with a growing wait (BR-24).
/// Same pattern as AppointmentExpiryService (Task 5): an error is logged and the job tries again next time.
/// </summary>
public class NotificationJobService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationJobService> _logger;
    private readonly NotificationSettings _settings;
    private readonly NotificationJobStatus _status;

    public NotificationJobService(IServiceScopeFactory scopeFactory, ILogger<NotificationJobService> logger,
                                  NotificationSettings settings, NotificationJobStatus status)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _settings = settings;
        _status = status;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_settings.JobIntervalSeconds));

        try
        {
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // App is shutting down.
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Facades are "scoped" (one per request), so create a scope for each run.
            using var scope = _scopeFactory.CreateScope();
            var facade = scope.ServiceProvider.GetRequiredService<INotificationFacade>();

            var result = await facade.RunJobAsync(stoppingToken);
            _status.Success(result.ToString(), result.Sent, result.Retrying + result.Failed);

            if (result.HasWork)
            {
                _logger.LogInformation("Notification job: {Result}", result);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Never stop the app because of this job. Try again next time.
            _status.Error(ex.Message);
            _logger.LogError(ex, "Notification job failed.");
        }
    }
}
