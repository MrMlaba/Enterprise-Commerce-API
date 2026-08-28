namespace EnterpriseCommerce.Domain.Entities;

public class OrderItem : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    /// <summary>
    /// Which InventoryItem this line's stock was reserved/fulfilled from — set at order creation.
    /// Lets cancellation release the exact reservation it made, and ties a shipment's stock decrement
    /// back to the specific warehouse it came from. Null only for orders placed before this existed.
    /// </summary>
    public Guid? InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    // Snapshots taken at order-creation time: an order must keep reflecting what the customer was
    // charged even if the product's name/price/SKU changes afterwards.
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}
