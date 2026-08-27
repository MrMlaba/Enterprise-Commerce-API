using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Domain.Entities;

/// <summary>
/// Immutable audit record of a single change to an <see cref="InventoryItem"/>'s on-hand quantity.
/// Created automatically whenever <see cref="InventoryItem"/> mutates its stock — never inserted directly.
/// </summary>
public class InventoryMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid InventoryItemId { get; set; }
    public InventoryItem InventoryItem { get; set; } = null!;

    public StockMovementType Type { get; set; }

    /// <summary>Signed change applied to QuantityOnHand (positive = stock in, negative = stock out).</summary>
    public int QuantityChange { get; set; }

    public string? Reason { get; set; }
    public Guid? RelatedOrderId { get; set; }
    public Guid? PerformedByUserId { get; set; }

    /// <summary>Correlates the paired out/in movements that make up a single warehouse-to-warehouse transfer.</summary>
    public Guid? TransferGroupId { get; set; }

    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
