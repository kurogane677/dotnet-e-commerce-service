using Ecommerce.Application.Order;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Api.Order;

public sealed class OrderExpirationWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<OrderExpirationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = configuration.GetValue("OrderExpiration:Enabled", true);
        if (!enabled)
        {
            logger.LogInformation("OrderExpirationWorker is disabled via configuration.");
            return;
        }

        var intervalMinutes = configuration.GetValue("OrderExpiration:IntervalMinutes", 5);
        if (intervalMinutes <= 0) intervalMinutes = 5;

        var ttlHours = configuration.GetValue("OrderExpiration:TtlHours", 24);
        if (ttlHours <= 0) ttlHours = 24;

        var ttl = TimeSpan.FromHours(ttlHours);
        var interval = TimeSpan.FromMinutes(intervalMinutes);

        logger.LogInformation(
            "OrderExpirationWorker started. Interval: {IntervalMinutes}m, TTL: {TtlHours}h.",
            intervalMinutes,
            ttlHours);

        using var timer = new PeriodicTimer(interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredOrdersAsync(ttl, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred while cancelling expired orders.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        logger.LogInformation("OrderExpirationWorker stopped.");
    }

    private async Task ProcessExpiredOrdersAsync(TimeSpan ttl, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
        var cancelledCount = await orderService.CancelExpiredOrdersAsync(ttl, limit: 50, ct);
        if (cancelledCount > 0)
        {
            logger.LogInformation("Cancelled {Count} expired pending order(s) and restored stock.", cancelledCount);
        }
    }
}
