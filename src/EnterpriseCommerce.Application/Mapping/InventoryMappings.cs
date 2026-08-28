using System.Linq.Expressions;
using EnterpriseCommerce.Application.DTOs.Inventory;
using EnterpriseCommerce.Domain.Entities;

namespace EnterpriseCommerce.Application.Mapping;

public static class InventoryMappings
{
    public static readonly Expression<Func<Warehouse, WarehouseDto>> ToWarehouseDto = w => new WarehouseDto
    {
        Id = w.Id,
        Name = w.Name,
        Code = w.Code,
        Address = w.Address,
        IsActive = w.IsActive
    };

    public static readonly Expression<Func<InventoryItem, InventoryItemDto>> ToItemDto = i => new InventoryItemDto
    {
        Id = i.Id,
        ProductId = i.ProductId,
        ProductName = i.Product.Name,
        Sku = i.Product.Sku,
        WarehouseId = i.WarehouseId,
        WarehouseName = i.Warehouse.Name,
        QuantityOnHand = i.QuantityOnHand,
        QuantityReserved = i.QuantityReserved,
        QuantityAvailable = i.QuantityOnHand - i.QuantityReserved
    };

    public static readonly Expression<Func<InventoryMovement, InventoryMovementDto>> ToMovementDto = m => new InventoryMovementDto
    {
        Id = m.Id,
        ProductId = m.InventoryItem.ProductId,
        Sku = m.InventoryItem.Product.Sku,
        WarehouseId = m.InventoryItem.WarehouseId,
        WarehouseName = m.InventoryItem.Warehouse.Name,
        Type = m.Type,
        QuantityChange = m.QuantityChange,
        Reason = m.Reason,
        RelatedOrderId = m.RelatedOrderId,
        PerformedByUserId = m.PerformedByUserId,
        OccurredAt = m.OccurredAt
    };
}
