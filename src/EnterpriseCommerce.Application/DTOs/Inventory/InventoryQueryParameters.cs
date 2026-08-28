using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Inventory;

public class InventoryQueryParameters
{
    [Range(1, int.MaxValue, ErrorMessage = "page must be at least 1.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "pageSize must be between 1 and 100.")]
    public int PageSize { get; init; } = 20;
}

public class InventoryMovementQueryParameters
{
    [Range(1, int.MaxValue, ErrorMessage = "page must be at least 1.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "pageSize must be between 1 and 100.")]
    public int PageSize { get; init; } = 20;

    public Guid? ProductId { get; init; }
    public Guid? WarehouseId { get; init; }
}
