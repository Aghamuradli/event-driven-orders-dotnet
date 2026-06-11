using Contracts;
using MassTransit;

namespace Inventory.Worker.Consumers;

/// <summary>Compensation handler — returns stock reserved by a now-cancelled order.</summary>
public sealed class ReleaseStockConsumer : IConsumer<ReleaseStock>
{
    private readonly StockStore _stock;
    private readonly ILogger<ReleaseStockConsumer> _logger;

    public ReleaseStockConsumer(StockStore stock, ILogger<ReleaseStockConsumer> logger)
    {
        _stock = stock;
        _logger = logger;
    }

    public Task Consume(ConsumeContext<ReleaseStock> context)
    {
        var msg = context.Message;
        _stock.Release(msg.Sku, msg.Quantity);
        _logger.LogInformation("Released {Qty} x {Sku} (order {OrderId})", msg.Quantity, msg.Sku, msg.OrderId);
        return Task.CompletedTask;
    }
}
