using EnterpriseCommerce.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseCommerce.Infrastructure.BackgroundServices;

/// <summary>
/// Periodically purges expired/revoked refresh tokens — every login and token refresh leaves a row
/// behind, so without this the RefreshTokens table grows without bound. Same per-pass DI scope
/// pattern as StaleOrderCancellationService, for the same reason.
/// </summary>
public class RefreshTokenCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RefreshTokenCleanupOptions _options;
    private readonly ILogger<RefreshTokenCleanupService> _logger;

    public RefreshTokenCleanupService(
        IServiceScopeFactory scopeFactory,
        IOptions<RefreshTokenCleanupOptions> options,
        ILogger<RefreshTokenCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Refresh token cleanup is disabled.");
            return;
        }

        using var timer = new PeriodicTimer(_options.CheckInterval);
        do
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Refresh token cleanup pass failed; will retry on the next interval.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var maintenanceService = scope.ServiceProvider.GetRequiredService<IMaintenanceService>();

        var deletedCount = await maintenanceService.CleanupExpiredRefreshTokensAsync(_options.RetentionPeriod, cancellationToken);
        if (deletedCount > 0)
            _logger.LogInformation("Purged {Count} expired/revoked refresh token(s).", deletedCount);
    }
}
