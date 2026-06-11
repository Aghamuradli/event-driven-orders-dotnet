using Contracts;
using MassTransit;

namespace Inventory.Worker.Consumers;

public sealed class ReserveStockConsumer : IConsumer<ReserveStock>
{
    private readonly StockStore _stock;
    private readonly ILogger<ReserveStockConsumer> _logger;

    public ReserveStockConsumer(StockStore stock, ILogger<ReserveStockConsumer> logger)
    {
        _stock = stock;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReserveStock> context)
    {
        var msg = context.Message;

        if (_stock.TryReserve(msg.Sku, msg.Quantity))
        {
            _logger.LogInformation("Reserved {Qty} x {Sku} for order {OrderId}", msg.Quantity, msg.Sku, msg.OrderId);
            await context.Publish(new StockReserved(msg.OrderId));
        }
        else
        {
            _logger.LogWarning("Insufficient stock for {Sku} (order {OrderId})", msg.Sku, msg.OrderId);
            await context.Publish(new StockRejected(msg.OrderId, $"Insufficient stock for {msg.Sku}"));
        }
    }
}
