using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Inventory;

// QuantityChange may be positive (stock found) or negative (damage, loss, correction) — it's a delta,
// not an absolute value. A first adjustment for a product+warehouse pair that has no InventoryItem
// yet creates one starting from zero.
public class AdjustInventoryRequest
{
    [Required]
    public Guid ProductId { get; init; }

    [Required]
    public Guid WarehouseId { get; init; }

    public int QuantityChange { get; init; }

    [Required, MaxLength(500)]
    public string Reason { get; init; } = string.Empty;
}
