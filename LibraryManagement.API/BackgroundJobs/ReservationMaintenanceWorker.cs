using LibraryManagement.API.Services.Interfaces;

namespace LibraryManagement.API.BackgroundJobs;

/// <summary>Periodically expires reservations that were not picked up in time and promotes the queue.</summary>
public class ReservationMaintenanceWorker(IServiceScopeFactory scopeFactory, ILogger<ReservationMaintenanceWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IReservationService>();
                var expired = await service.ExpireStaleAsync(stoppingToken);
                if (expired > 0)
                    logger.LogInformation("Expired {Count} unclaimed reservation(s).", expired);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Reservation maintenance run failed.");
            }
        } while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try
        {
            return await timer.WaitForNextTickAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
