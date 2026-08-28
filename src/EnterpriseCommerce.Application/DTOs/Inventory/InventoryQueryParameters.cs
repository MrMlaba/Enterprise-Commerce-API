namespace EnterpriseCommerce.Application.DTOs.Inventory;

// Validated by InventoryQueryParametersValidator (Application/Validators/Inventory).
public class InventoryQueryParameters
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

// Validated by InventoryMovementQueryParametersValidator (Application/Validators/Inventory).
public class InventoryMovementQueryParameters
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public Guid? ProductId { get; init; }
    public Guid? WarehouseId { get; init; }
}
