using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.API.Services;

/// <summary>
/// Periodic background worker (User Story 5) that scans active waitlist requests
/// against current pharmacy inventory updates.
/// </summary>
public class WaitlistMonitorBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WaitlistMonitorBackgroundService> _logger;
    private static readonly TimeSpan ScanInterval = TimeSpan.FromMinutes(1);

    public WaitlistMonitorBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<WaitlistMonitorBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var waitlists = scope.ServiceProvider.GetRequiredService<IWaitlistService>();
                var matchCount = await waitlists.ScanAllWaitlistsAndNotifyAsync();
                if (matchCount > 0)
                {
                    _logger.LogInformation(
                        "Waitlist inventory scan found {MatchCount} in-stock match(es) within patient radius.",
                        matchCount
                    );
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Waitlist background inventory scan skipped (database may not be reachable yet).");
            }

            try
            {
                await Task.Delay(ScanInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
