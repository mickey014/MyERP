using MyERP.Application.Abstractions.Security;

namespace MyERP.Web.BackgroundServices;

/// <summary>
/// Periodically deactivates accounts whose administrator-set access expiry has
/// passed, even when the user no longer has a browser open.
/// </summary>
public sealed class AccessExpirySweeper(
    IServiceScopeFactory scopeFactory,
    ILogger<AccessExpirySweeper> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var expiry = scope.ServiceProvider.GetRequiredService<IAccessExpiryService>();
                    await expiry.DeactivateExpiredAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Access expiry sweep failed.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown.
        }
    }
}
