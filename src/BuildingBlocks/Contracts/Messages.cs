namespace Contracts;

// ─────────────────────────────────────────────────────────────────────────────
// Messages shared across services. Correlated by OrderId.
//   Commands  -> sent to a specific service ("do this")
//   Events    -> published facts ("this happened")
// ─────────────────────────────────────────────────────────────────────────────

// Commands
public record ReserveStock(Guid OrderId, string Sku, int Quantity);
public record ReleaseStock(Guid OrderId, string Sku, int Quantity);
public record ProcessPayment(Guid OrderId, decimal Amount);

// Events
public record OrderSubmitted(Guid OrderId, string CustomerEmail, string Sku, int Quantity, decimal Amount);
public record StockReserved(Guid OrderId);
public record StockRejected(Guid OrderId, string Reason);
public record PaymentCompleted(Guid OrderId);
public record PaymentFailed(Guid OrderId, string Reason);
public record OrderCompleted(Guid OrderId, string CustomerEmail);
public record OrderCancelled(Guid OrderId, string Reason);
