using System.Collections.Concurrent;

namespace Inventory.Worker;

/// <summary>
/// In-memory stock for the demo. In a real system this would be the Inventory
/// service's own database (database-per-service).
/// </summary>
public sealed class StockStore
{
    private readonly ConcurrentDictionary<string, int> _stock = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SKU-1"] = 100,
        ["SKU-2"] = 5,
        ["SKU-3"] = 0   // always rejects — handy for testing the failure path
    };

    public bool TryReserve(string sku, int quantity) =>
        _stock.TryGetValue(sku, out var available)
        && available >= quantity
        && _stock.TryUpdate(sku, available - quantity, available);

    public void Release(string sku, int quantity) =>
        _stock.AddOrUpdate(sku, quantity, (_, current) => current + quantity);
}
