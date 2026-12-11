using MediCare.Facade.Interface;
using MediCare.Framework;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Referral (Task 17). Runs in the background every few minutes.
/// Pending / Accepted referrals whose record access time has passed become Expired.
/// (The screens already treat them as expired at once; this job writes the status to the database
/// and the audit log, user = System.)
/// </summary>
public class ReferralExpiryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReferralExpiryService> _logger;

    public ReferralExpiryService(IServiceScopeFactory scopeFactory, ILogger<ReferralExpiryService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(ReferralRules.ExpiryJobMinutes));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var facade = scope.ServiceProvider.GetRequiredService<IReferralFacade>();

                    var count = await facade.ExpireOverdueAsync();

                    if (count > 0)
                    {
                        _logger.LogInformation("{Count} referral(s) expired.", count);
                    }
                }
                catch (Exception ex)
                {
                    // Never stop the app because of this job. Try again next time.
                    _logger.LogError(ex, "Referral expiry job failed.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // App is shutting down.
        }
    }
}
