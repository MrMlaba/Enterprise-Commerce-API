using EnterpriseCommerce.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseCommerce.Infrastructure.BackgroundServices;

/// <summary>
/// Periodically cancels Pending orders that were never paid, releasing their stock reservation —
/// otherwise an abandoned checkout holds inventory hostage forever, since nothing else ever revisits
/// a Pending order. Runs in its own DI scope per pass (BackgroundService itself is a singleton, but
/// IOrderService/the DbContext underneath it are scoped) via IServiceScopeFactory, the standard
/// pattern for resolving scoped services from a singleton hosted service.
/// </summary>
public class StaleOrderCancellationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly StaleOrderCancellationOptions _options;
    private readonly ILogger<StaleOrderCancellationService> _logger;

    public StaleOrderCancellationService(
        IServiceScopeFactory scopeFactory,
        IOptions<StaleOrderCancellationOptions> options,
        ILogger<StaleOrderCancellationService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Stale order cancellation is disabled.");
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
                // A failed pass shouldn't kill the whole hosted service — log and retry next interval.
                _logger.LogError(ex, "Stale order cancellation pass failed; will retry on the next interval.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();

        var cancelledCount = await orderService.CancelStaleOrdersAsync(_options.OrderTimeout, cancellationToken);
        if (cancelledCount > 0)
            _logger.LogInformation("Automatically cancelled {Count} stale pending order(s).", cancelledCount);
    }
}
