using EnterpriseCommerce.Application.DTOs.Inventory;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class InventoryServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly InventoryService _sut;
    private readonly Category _category = new() { Name = "Electronics", Slug = "electronics" };
    private readonly Guid _userId = Guid.NewGuid();

    public InventoryServiceTests()
    {
        _sut = new InventoryService(_db);
        TestDbContextFactory.AddTestUser(_db, _userId);
        _db.Categories.Add(_category);
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private Product AddProduct()
    {
        var product = new Product
        {
            Name = "Widget", Description = "d", Sku = Guid.NewGuid().ToString("N")[..12],
            Price = 10m, CategoryId = _category.Id, Status = ProductStatus.Active
        };
        _db.Products.Add(product);
        _db.SaveChanges();
        return product;
    }

    private Warehouse AddWarehouse(string code = "WH1")
    {
        var warehouse = new Warehouse { Name = code, Code = code };
        _db.Warehouses.Add(warehouse);
        _db.SaveChanges();
        return warehouse;
    }

    [Fact]
    public async Task AdjustAsync_NoExistingInventoryItem_CreatesItAndApplies()
    {
        var product = AddProduct();
        var warehouse = AddWarehouse();

        var result = await _sut.AdjustAsync(
            new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = warehouse.Id, QuantityChange = 15, Reason = "Initial stock" },
            _userId);

        Assert.Equal(15, result.QuantityOnHand);
        Assert.Equal(0, result.QuantityReserved);
        var movement = Assert.Single(_db.InventoryMovements);
        Assert.Equal(StockMovementType.Adjustment, movement.Type);
        Assert.Equal(15, movement.QuantityChange);
        Assert.Equal(_userId, movement.PerformedByUserId);
    }

    [Fact]
    public async Task AdjustAsync_ExistingInventoryItem_AppliesDeltaToExistingRow()
    {
        var product = AddProduct();
        var warehouse = AddWarehouse();
        await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = warehouse.Id, QuantityChange = 10, Reason = "r1" }, _userId);

        var result = await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = warehouse.Id, QuantityChange = -3, Reason = "r2" }, _userId);

        Assert.Equal(7, result.QuantityOnHand);
        Assert.Single(_db.InventoryItems); // still one row for this product+warehouse pair
        Assert.Equal(2, _db.InventoryMovements.Count());
    }

    [Fact]
    public async Task AdjustAsync_NonExistentProduct_ThrowsNotFoundException()
    {
        var warehouse = AddWarehouse();

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.AdjustAsync(
            new AdjustInventoryRequest { ProductId = Guid.NewGuid(), WarehouseId = warehouse.Id, QuantityChange = 5, Reason = "r" }, _userId));
    }

    [Fact]
    public async Task AdjustAsync_NonExistentWarehouse_ThrowsNotFoundException()
    {
        var product = AddProduct();

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.AdjustAsync(
            new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = Guid.NewGuid(), QuantityChange = 5, Reason = "r" }, _userId));
    }

    [Fact]
    public async Task AdjustAsync_NegativeAdjustmentBelowReserved_ThrowsInvalidQuantityException()
    {
        var product = AddProduct();
        var warehouse = AddWarehouse();
        await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = warehouse.Id, QuantityChange = 10, Reason = "stock" }, _userId);
        var item = _db.InventoryItems.Single();
        item.Reserve(4);
        _db.SaveChanges();

        // On hand 10, reserved 4 — an adjustment of -8 would leave 2 on hand but 4 still reserved.
        await Assert.ThrowsAsync<InvalidQuantityException>(() => _sut.AdjustAsync(
            new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = warehouse.Id, QuantityChange = -8, Reason = "bad" }, _userId));
    }

    [Fact]
    public async Task TransferAsync_MovesStockBetweenWarehouses_CreatesDestinationItemAndBothMovements()
    {
        var product = AddProduct();
        var source = AddWarehouse("SRC");
        var destination = AddWarehouse("DST");
        await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = source.Id, QuantityChange = 20, Reason = "stock" }, _userId);

        await _sut.TransferAsync(
            new TransferInventoryRequest { ProductId = product.Id, SourceWarehouseId = source.Id, DestinationWarehouseId = destination.Id, Quantity = 8 },
            _userId);

        var sourceItem = _db.InventoryItems.Single(i => i.WarehouseId == source.Id);
        var destinationItem = _db.InventoryItems.Single(i => i.WarehouseId == destination.Id);
        Assert.Equal(12, sourceItem.QuantityOnHand);
        Assert.Equal(8, destinationItem.QuantityOnHand);

        var movements = _db.InventoryMovements.Where(m => m.Type == StockMovementType.Transfer).ToList();
        Assert.Equal(2, movements.Count);
        Assert.Equal(movements[0].TransferGroupId, movements[1].TransferGroupId);
        Assert.Contains(movements, m => m.QuantityChange == -8);
        Assert.Contains(movements, m => m.QuantityChange == 8);
    }

    [Fact]
    public async Task TransferAsync_SameSourceAndDestination_ThrowsBadRequestException()
    {
        var product = AddProduct();
        var warehouse = AddWarehouse();

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.TransferAsync(
            new TransferInventoryRequest { ProductId = product.Id, SourceWarehouseId = warehouse.Id, DestinationWarehouseId = warehouse.Id, Quantity = 1 }, _userId));
    }

    [Fact]
    public async Task TransferAsync_NoStockAtSource_ThrowsNotFoundException()
    {
        var product = AddProduct();
        var source = AddWarehouse("SRC");
        var destination = AddWarehouse("DST");

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.TransferAsync(
            new TransferInventoryRequest { ProductId = product.Id, SourceWarehouseId = source.Id, DestinationWarehouseId = destination.Id, Quantity = 1 }, _userId));
    }

    [Fact]
    public async Task TransferAsync_InsufficientStockAtSource_ThrowsInsufficientStockException_NoPartialTransfer()
    {
        var product = AddProduct();
        var source = AddWarehouse("SRC");
        var destination = AddWarehouse("DST");
        await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = source.Id, QuantityChange = 5, Reason = "stock" }, _userId);

        await Assert.ThrowsAsync<InsufficientStockException>(() => _sut.TransferAsync(
            new TransferInventoryRequest { ProductId = product.Id, SourceWarehouseId = source.Id, DestinationWarehouseId = destination.Id, Quantity = 10 }, _userId));

        Assert.Equal(5, _db.InventoryItems.Single(i => i.WarehouseId == source.Id).QuantityOnHand);
        Assert.Empty(_db.InventoryItems.Where(i => i.WarehouseId == destination.Id));
    }

    [Fact]
    public async Task GetByProductAsync_NonExistentProduct_ThrowsNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByProductAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByProductAsync_ReturnsOneRowPerWarehouse()
    {
        var product = AddProduct();
        var wh1 = AddWarehouse("WH1");
        var wh2 = AddWarehouse("WH2");
        await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = wh1.Id, QuantityChange = 3, Reason = "r" }, _userId);
        await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = product.Id, WarehouseId = wh2.Id, QuantityChange = 7, Reason = "r" }, _userId);

        var result = await _sut.GetByProductAsync(product.Id);

        Assert.Equal(2, result.Count);
        Assert.Equal(10, result.Sum(i => i.QuantityOnHand));
    }

    [Fact]
    public async Task GetMovementsAsync_FiltersByProductAndWarehouse()
    {
        var productA = AddProduct();
        var productB = AddProduct();
        var wh1 = AddWarehouse("WH1");
        var wh2 = AddWarehouse("WH2");
        await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = productA.Id, WarehouseId = wh1.Id, QuantityChange = 5, Reason = "a" }, _userId);
        await _sut.AdjustAsync(new AdjustInventoryRequest { ProductId = productB.Id, WarehouseId = wh2.Id, QuantityChange = 5, Reason = "b" }, _userId);

        var byProduct = await _sut.GetMovementsAsync(new InventoryMovementQueryParameters { ProductId = productA.Id });
        Assert.Single(byProduct.Items);
        Assert.Equal(productA.Id, byProduct.Items[0].ProductId);

        var byWarehouse = await _sut.GetMovementsAsync(new InventoryMovementQueryParameters { WarehouseId = wh2.Id });
        Assert.Single(byWarehouse.Items);
        Assert.Equal(wh2.Id, byWarehouse.Items[0].WarehouseId);
    }
}
