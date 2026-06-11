using Contracts;
using MassTransit;

namespace Notification.Worker.Consumers;

public sealed class OrderCompletedConsumer : IConsumer<OrderCompleted>
{
    private readonly ILogger<OrderCompletedConsumer> _logger;
    public OrderCompletedConsumer(ILogger<OrderCompletedConsumer> logger) => _logger = logger;

    public Task Consume(ConsumeContext<OrderCompleted> context)
    {
        // In a real system: send an email / push notification.
        _logger.LogInformation("📧 Order {OrderId} confirmed — notifying {Email}",
            context.Message.OrderId, context.Message.CustomerEmail);
        return Task.CompletedTask;
    }
}

public sealed class OrderCancelledConsumer : IConsumer<OrderCancelled>
{
    private readonly ILogger<OrderCancelledConsumer> _logger;
    public OrderCancelledConsumer(ILogger<OrderCancelledConsumer> logger) => _logger = logger;

    public Task Consume(ConsumeContext<OrderCancelled> context)
    {
        _logger.LogWarning("📧 Order {OrderId} cancelled — reason: {Reason}",
            context.Message.OrderId, context.Message.Reason);
        return Task.CompletedTask;
    }
}
