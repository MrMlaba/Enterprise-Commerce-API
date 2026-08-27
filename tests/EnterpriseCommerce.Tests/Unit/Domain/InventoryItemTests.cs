using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;

namespace EnterpriseCommerce.Tests.Unit.Domain;

public class InventoryItemTests
{
    private static InventoryItem CreateItemWithStock(int onHand)
    {
        var item = new InventoryItem { ProductId = Guid.NewGuid(), WarehouseId = Guid.NewGuid() };
        item.Receive(onHand, StockMovementType.Purchase, "initial stock");
        return item;
    }

    [Fact]
    public void Receive_IncreasesOnHand_AndRecordsMovement()
    {
        var item = new InventoryItem { ProductId = Guid.NewGuid(), WarehouseId = Guid.NewGuid() };

        item.Receive(50, StockMovementType.Purchase, "PO-123");

        Assert.Equal(50, item.QuantityOnHand);
        Assert.Equal(50, item.QuantityAvailable);
        Assert.Single(item.Movements);
        Assert.Equal(StockMovementType.Purchase, item.Movements.Single().Type);
        Assert.Equal(50, item.Movements.Single().QuantityChange);
    }

    [Fact]
    public void Reserve_WithinAvailable_Succeeds()
    {
        var item = CreateItemWithStock(10);

        item.Reserve(4);

        Assert.Equal(10, item.QuantityOnHand);
        Assert.Equal(4, item.QuantityReserved);
        Assert.Equal(6, item.QuantityAvailable);
    }

    [Fact]
    public void Reserve_MoreThanAvailable_ThrowsInsufficientStock()
    {
        var item = CreateItemWithStock(5);

        Assert.Throws<InsufficientStockException>(() => item.Reserve(6));
    }

    [Fact]
    public void Fulfill_ConvertsReservationIntoCompletedSale()
    {
        var item = CreateItemWithStock(10);
        item.Reserve(4);

        item.Fulfill(4, relatedOrderId: Guid.NewGuid());

        Assert.Equal(6, item.QuantityOnHand);
        Assert.Equal(0, item.QuantityReserved);
        Assert.Contains(item.Movements, m => m.Type == StockMovementType.Sale && m.QuantityChange == -4);
    }

    [Fact]
    public void Fulfill_MoreThanReserved_Throws()
    {
        var item = CreateItemWithStock(10);
        item.Reserve(2);

        Assert.Throws<InvalidQuantityException>(() => item.Fulfill(3));
    }

    [Fact]
    public void Adjust_NegativeBelowReserved_Throws()
    {
        var item = CreateItemWithStock(10);
        item.Reserve(8);

        Assert.Throws<InvalidQuantityException>(() => item.Adjust(-5, "damaged stock"));
    }

    [Fact]
    public void TransferOutAndIn_ShareTransferGroupId()
    {
        var source = CreateItemWithStock(20);
        var destination = new InventoryItem { ProductId = source.ProductId, WarehouseId = Guid.NewGuid() };
        var transferGroupId = Guid.NewGuid();

        source.TransferOut(5, transferGroupId);
        destination.TransferIn(5, transferGroupId);

        Assert.Equal(15, source.QuantityOnHand);
        Assert.Equal(5, destination.QuantityOnHand);
        Assert.Equal(transferGroupId, source.Movements.Last().TransferGroupId);
        Assert.Equal(transferGroupId, destination.Movements.Single().TransferGroupId);
    }
}
