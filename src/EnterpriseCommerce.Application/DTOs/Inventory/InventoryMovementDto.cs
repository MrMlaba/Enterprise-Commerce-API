using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Inventory;

public class InventoryMovementDto
{
    public Guid Id { get; init; }
    public Guid ProductId { get; init; }
    public string Sku { get; init; } = string.Empty;
    public Guid WarehouseId { get; init; }
    public string WarehouseName { get; init; } = string.Empty;
    public StockMovementType Type { get; init; }
    public int QuantityChange { get; init; }
    public string? Reason { get; init; }
    public Guid? RelatedOrderId { get; init; }
    public Guid? PerformedByUserId { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
}
