using MassTransit;

namespace Order.Api.Sagas;

/// <summary>Persistent saga instance — also serves as the order's status record.</summary>
public class OrderState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }   // == OrderId
    public string CurrentState { get; set; } = default!;

    public string CustomerEmail { get; set; } = default!;
    public string Sku { get; set; } = default!;
    public int Quantity { get; set; }
    public decimal Amount { get; set; }

    public DateTime SubmittedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Reason { get; set; }
}
