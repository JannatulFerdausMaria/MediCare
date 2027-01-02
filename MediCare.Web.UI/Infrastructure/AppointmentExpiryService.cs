using MediCare.Facade.Interface;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Runs in the background every minute.
/// Pending (held) appointments that were not confirmed in time become Expired,
/// so the slot is free again for other patients. Task 26: free slots are offered to the waitlist.
/// </summary>
public class AppointmentExpiryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AppointmentExpiryService> _logger;

    public AppointmentExpiryService(IServiceScopeFactory scopeFactory, ILogger<AppointmentExpiryService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    // Facades are "scoped" (one per request), so create a scope for each run.
                    using var scope = _scopeFactory.CreateScope();
                    var facade = scope.ServiceProvider.GetRequiredService<IAppointmentFacade>();

                    var count = await facade.ExpireOverdueHoldsAsync();

                    if (count > 0)
                    {
                        _logger.LogInformation("{Count} appointment hold(s) expired.", count);
                    }

                    // Task 26: a slot can also become free in other ways (leave cancelled, new schedule).
                    var offers = await facade.ProcessWaitlistAsync();

                    if (offers > 0)
                    {
                        _logger.LogInformation("{Count} waitlist offer(s) made.", offers);
                    }
                }
                catch (Exception ex)
                {
                    // Never stop the app because of this job. Try again next minute.
                    _logger.LogError(ex, "Appointment expiry job failed.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // App is shutting down.
        }
    }
}
