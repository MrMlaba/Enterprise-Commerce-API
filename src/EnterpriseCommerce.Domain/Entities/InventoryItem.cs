using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;

namespace EnterpriseCommerce.Domain.Entities;

/// <summary>
/// The authoritative record of how much of a <see cref="Product"/> is stocked at a <see cref="Warehouse"/>.
/// All stock mutation goes through the guarded methods below so every change is validated and produces
/// an <see cref="InventoryMovement"/> audit record — nothing should assign QuantityOnHand/QuantityReserved directly.
/// </summary>
public class InventoryItem : BaseEntity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public int QuantityOnHand { get; private set; }
    public int QuantityReserved { get; private set; }
    public int QuantityAvailable => QuantityOnHand - QuantityReserved;

    /// <summary>Concurrency token mapped to PostgreSQL's xmin system column, guarding against lost stock updates.</summary>
    public uint RowVersion { get; set; }

    public ICollection<InventoryMovement> Movements { get; set; } = new List<InventoryMovement>();

    /// <summary>Increases on-hand stock from a purchase order or a customer return.</summary>
    public void Receive(int quantity, StockMovementType type, string? reason = null, Guid? performedByUserId = null)
    {
        if (quantity <= 0)
            throw new InvalidQuantityException("Received quantity must be greater than zero.");
        if (type is not (StockMovementType.Purchase or StockMovementType.Return))
            throw new InvalidQuantityException($"'{type}' cannot be used to increase stock via Receive.");

        QuantityOnHand += quantity;
        RecordMovement(type, quantity, reason, performedByUserId, relatedOrderId: null);
    }

    /// <summary>Reserves available stock for a pending order without moving on-hand stock yet.</summary>
    public void Reserve(int quantity)
    {
        if (quantity <= 0)
            throw new InvalidQuantityException("Reserved quantity must be greater than zero.");
        if (quantity > QuantityAvailable)
            throw new InsufficientStockException(ProductId.ToString(), quantity, QuantityAvailable);

        QuantityReserved += quantity;
    }

    /// <summary>Releases a previously made reservation, e.g. an abandoned cart or an order cancelled pre-fulfillment.</summary>
    public void Release(int quantity)
    {
        if (quantity <= 0)
            throw new InvalidQuantityException("Released quantity must be greater than zero.");
        if (quantity > QuantityReserved)
            throw new InvalidQuantityException("Cannot release more than is currently reserved.");

        QuantityReserved -= quantity;
    }

    /// <summary>Converts a reservation into a completed sale, removing the stock from both on-hand and reserved.</summary>
    public void Fulfill(int quantity, Guid? relatedOrderId = null, Guid? performedByUserId = null)
    {
        if (quantity <= 0)
            throw new InvalidQuantityException("Fulfilled quantity must be greater than zero.");
        if (quantity > QuantityReserved)
            throw new InvalidQuantityException("Cannot fulfill more than is currently reserved.");

        QuantityReserved -= quantity;
        QuantityOnHand -= quantity;
        RecordMovement(StockMovementType.Sale, -quantity, "Order fulfilled", performedByUserId, relatedOrderId);
    }

    /// <summary>Manual correction such as a stock take or damage write-off. Quantity change may be positive or negative.</summary>
    public void Adjust(int quantityChange, string reason, Guid? performedByUserId = null)
    {
        if (quantityChange == 0)
            throw new InvalidQuantityException("Adjustment quantity change cannot be zero.");
        if (QuantityOnHand + quantityChange < QuantityReserved)
            throw new InvalidQuantityException("Adjustment would leave fewer units on hand than are currently reserved.");

        QuantityOnHand += quantityChange;
        RecordMovement(StockMovementType.Adjustment, quantityChange, reason, performedByUserId, relatedOrderId: null);
    }

    /// <summary>Removes stock as the outbound half of a warehouse-to-warehouse transfer.</summary>
    public void TransferOut(int quantity, Guid transferGroupId, Guid? performedByUserId = null)
    {
        if (quantity <= 0)
            throw new InvalidQuantityException("Transferred quantity must be greater than zero.");
        if (quantity > QuantityAvailable)
            throw new InsufficientStockException(ProductId.ToString(), quantity, QuantityAvailable);

        QuantityOnHand -= quantity;
        RecordMovement(StockMovementType.Transfer, -quantity, "Warehouse transfer (out)", performedByUserId, relatedOrderId: null, transferGroupId);
    }

    /// <summary>Adds stock as the inbound half of a warehouse-to-warehouse transfer.</summary>
    public void TransferIn(int quantity, Guid transferGroupId, Guid? performedByUserId = null)
    {
        if (quantity <= 0)
            throw new InvalidQuantityException("Transferred quantity must be greater than zero.");

        QuantityOnHand += quantity;
        RecordMovement(StockMovementType.Transfer, quantity, "Warehouse transfer (in)", performedByUserId, relatedOrderId: null, transferGroupId);
    }

    private void RecordMovement(
        StockMovementType type,
        int quantityChange,
        string? reason,
        Guid? performedByUserId,
        Guid? relatedOrderId,
        Guid? transferGroupId = null)
    {
        Movements.Add(new InventoryMovement
        {
            InventoryItemId = Id,
            Type = type,
            QuantityChange = quantityChange,
            Reason = reason,
            PerformedByUserId = performedByUserId,
            RelatedOrderId = relatedOrderId,
            TransferGroupId = transferGroupId
        });
    }
}
