using Contracts;
using MassTransit;

namespace Payment.Worker.Consumers;

/// <summary>
/// Simulated payment gateway. Rule for the demo: orders over 1000 are declined,
/// which exercises the saga's compensation path (stock gets released).
/// </summary>
public sealed class ProcessPaymentConsumer : IConsumer<ProcessPayment>
{
    private const decimal Limit = 1000m;
    private readonly ILogger<ProcessPaymentConsumer> _logger;

    public ProcessPaymentConsumer(ILogger<ProcessPaymentConsumer> logger) => _logger = logger;

    public async Task Consume(ConsumeContext<ProcessPayment> context)
    {
        var msg = context.Message;
        await Task.Delay(500); // simulate a gateway call

        if (msg.Amount > Limit)
        {
            _logger.LogWarning("Payment declined for order {OrderId} (amount {Amount})", msg.OrderId, msg.Amount);
            await context.Publish(new PaymentFailed(msg.OrderId, $"Amount {msg.Amount} exceeds limit {Limit}"));
        }
        else
        {
            _logger.LogInformation("Payment captured for order {OrderId} (amount {Amount})", msg.OrderId, msg.Amount);
            await context.Publish(new PaymentCompleted(msg.OrderId));
        }
    }
}
