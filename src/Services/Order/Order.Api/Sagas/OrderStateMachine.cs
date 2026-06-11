using Contracts;
using MassTransit;

namespace Order.Api.Sagas;

/// <summary>
/// Orchestrates the order lifecycle across services:
///   Submitted → AwaitingStock → AwaitingPayment → Completed
///                    │ rejected        │ failed (compensate: release stock)
///                    └────────────────┴──────────────► Cancelled
/// </summary>
public class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    public State AwaitingStock { get; private set; } = default!;
    public State AwaitingPayment { get; private set; } = default!;
    public State Completed { get; private set; } = default!;
    public State Cancelled { get; private set; } = default!;

    public Event<OrderSubmitted> OrderSubmitted { get; private set; } = default!;
    public Event<StockReserved> StockReserved { get; private set; } = default!;
    public Event<StockRejected> StockRejected { get; private set; } = default!;
    public Event<PaymentCompleted> PaymentCompleted { get; private set; } = default!;
    public Event<PaymentFailed> PaymentFailed { get; private set; } = default!;

    public OrderStateMachine()
    {
        InstanceState(x => x.CurrentState);

        // Correlate every message to the saga by OrderId.
        Event(() => OrderSubmitted, e => e.CorrelateById(m => m.Message.OrderId));
        Event(() => StockReserved, e => e.CorrelateById(m => m.Message.OrderId));
        Event(() => StockRejected, e => e.CorrelateById(m => m.Message.OrderId));
        Event(() => PaymentCompleted, e => e.CorrelateById(m => m.Message.OrderId));
        Event(() => PaymentFailed, e => e.CorrelateById(m => m.Message.OrderId));

        Initially(
            When(OrderSubmitted)
                .Then(ctx =>
                {
                    ctx.Saga.CustomerEmail = ctx.Message.CustomerEmail;
                    ctx.Saga.Sku = ctx.Message.Sku;
                    ctx.Saga.Quantity = ctx.Message.Quantity;
                    ctx.Saga.Amount = ctx.Message.Amount;
                    ctx.Saga.SubmittedAt = DateTime.UtcNow;
                })
                .Publish(ctx => new ReserveStock(ctx.Saga.CorrelationId, ctx.Saga.Sku, ctx.Saga.Quantity))
                .TransitionTo(AwaitingStock));

        During(AwaitingStock,
            When(StockReserved)
                .Publish(ctx => new ProcessPayment(ctx.Saga.CorrelationId, ctx.Saga.Amount))
                .TransitionTo(AwaitingPayment),
            When(StockRejected)
                .Then(ctx => ctx.Saga.Reason = ctx.Message.Reason)
                .Publish(ctx => new OrderCancelled(ctx.Saga.CorrelationId, ctx.Message.Reason))
                .TransitionTo(Cancelled));

        During(AwaitingPayment,
            When(PaymentCompleted)
                .Then(ctx => ctx.Saga.CompletedAt = DateTime.UtcNow)
                .Publish(ctx => new OrderCompleted(ctx.Saga.CorrelationId, ctx.Saga.CustomerEmail))
                .TransitionTo(Completed),
            When(PaymentFailed)
                .Then(ctx => ctx.Saga.Reason = ctx.Message.Reason)
                // Compensation: give the reserved stock back.
                .Publish(ctx => new ReleaseStock(ctx.Saga.CorrelationId, ctx.Saga.Sku, ctx.Saga.Quantity))
                .Publish(ctx => new OrderCancelled(ctx.Saga.CorrelationId, ctx.Message.Reason))
                .TransitionTo(Cancelled));
    }
}
