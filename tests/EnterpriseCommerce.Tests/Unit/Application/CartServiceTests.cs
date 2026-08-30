using EnterpriseCommerce.Application.DTOs.Cart;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class CartServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly CartService _sut;
    private readonly Category _category = new() { Name = "Electronics", Slug = "electronics" };
    private readonly Guid _userId = Guid.NewGuid();

    public CartServiceTests()
    {
        _sut = new CartService(_db);
        TestDbContextFactory.AddTestUser(_db, _userId);
        _db.Categories.Add(_category);
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private Product AddProduct(decimal price = 100m, int stockOnHand = 10, ProductStatus status = ProductStatus.Active, string currency = "USD")
    {
        var product = new Product
        {
            Name = "Widget",
            Description = "d",
            Sku = Guid.NewGuid().ToString("N")[..12],
            Price = price,
            Currency = currency,
            CategoryId = _category.Id,
            Status = status
        };
        _db.Products.Add(product);
        _db.SaveChanges();

        if (stockOnHand > 0)
        {
            var warehouse = new Warehouse { Name = "Main", Code = Guid.NewGuid().ToString("N")[..8] };
            var item = new InventoryItem { ProductId = product.Id, WarehouseId = warehouse.Id };
            item.Receive(stockOnHand, StockMovementType.Purchase);
            _db.Warehouses.Add(warehouse);
            _db.InventoryItems.Add(item);
            _db.SaveChanges();
        }

        return product;
    }

    [Fact]
    public async Task GetCartAsync_NoExistingCart_CreatesEmptyCart()
    {
        var cart = await _sut.GetCartAsync(_userId);

        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.Subtotal);
        Assert.Single(_db.Carts.Where(c => c.UserId == _userId));
    }

    [Fact]
    public async Task GetCartAsync_CalledTwice_ReusesSameCart()
    {
        var first = await _sut.GetCartAsync(_userId);
        var second = await _sut.GetCartAsync(_userId);

        Assert.Equal(first.Id, second.Id);
    }

    [Fact]
    public async Task AddItemAsync_NewProduct_AddsLine()
    {
        var product = AddProduct();

        var cart = await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 2 });

        var line = Assert.Single(cart.Items);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(200m, line.LineTotal);
        Assert.Equal(200m, cart.Subtotal);
        Assert.Equal(2, cart.TotalItems);
    }

    [Fact]
    public async Task AddItemAsync_ProductAlreadyInCart_IncreasesQuantity_DoesNotDuplicateLine()
    {
        var product = AddProduct(stockOnHand: 10);

        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 2 });
        var cart = await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 3 });

        var line = Assert.Single(cart.Items);
        Assert.Equal(5, line.Quantity);
    }

    [Fact]
    public async Task AddItemAsync_ExceedsAvailableStock_ThrowsInsufficientStockException()
    {
        var product = AddProduct(stockOnHand: 3);

        await Assert.ThrowsAsync<InsufficientStockException>(
            () => _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 4 }));
    }

    [Fact]
    public async Task AddItemAsync_OutOfStockProduct_ThrowsInsufficientStockException()
    {
        var product = AddProduct(stockOnHand: 0);

        await Assert.ThrowsAsync<InsufficientStockException>(
            () => _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 1 }));
    }

    [Fact]
    public async Task AddItemAsync_SecondAddThatWouldExceedStock_ThrowsAndDoesNotChangeCart()
    {
        var product = AddProduct(stockOnHand: 5);
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 4 });

        await Assert.ThrowsAsync<InsufficientStockException>(
            () => _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 2 })); // 4 + 2 = 6 > 5 available

        var cart = await _sut.GetCartAsync(_userId);
        Assert.Equal(4, cart.Items.Single().Quantity); // unchanged
    }

    [Fact]
    public async Task AddItemAsync_DiscontinuedProduct_ThrowsNotFoundException()
    {
        var product = AddProduct(status: ProductStatus.Discontinued);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 1 }));
    }

    [Fact]
    public async Task AddItemAsync_NonExistentProduct_ThrowsNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = Guid.NewGuid(), Quantity = 1 }));
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_ValidQuantity_SetsExactQuantity()
    {
        var product = AddProduct(stockOnHand: 10);
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 2 });

        var cart = await _sut.UpdateItemQuantityAsync(_userId, product.Id, new UpdateCartItemRequest { Quantity = 7 });

        Assert.Equal(7, cart.Items.Single().Quantity); // set, not additive
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_ExceedsStock_ThrowsInsufficientStockException()
    {
        var product = AddProduct(stockOnHand: 5);
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 2 });

        await Assert.ThrowsAsync<InsufficientStockException>(
            () => _sut.UpdateItemQuantityAsync(_userId, product.Id, new UpdateCartItemRequest { Quantity = 6 }));
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_ProductNotInCart_ThrowsNotFoundException()
    {
        var product = AddProduct();

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.UpdateItemQuantityAsync(_userId, product.Id, new UpdateCartItemRequest { Quantity = 1 }));
    }

    [Fact]
    public async Task RemoveItemAsync_RemovesLine()
    {
        var product = AddProduct();
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 1 });

        var cart = await _sut.RemoveItemAsync(_userId, product.Id);

        Assert.Empty(cart.Items);
    }

    [Fact]
    public async Task RemoveItemAsync_ProductNotInCart_ThrowsNotFoundException()
    {
        var product = AddProduct();

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.RemoveItemAsync(_userId, product.Id));
    }

    [Fact]
    public async Task ClearCartAsync_RemovesAllLines()
    {
        var productA = AddProduct();
        var productB = AddProduct();
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = productA.Id, Quantity = 1 });
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = productB.Id, Quantity = 1 });

        await _sut.ClearCartAsync(_userId);

        var cart = await _sut.GetCartAsync(_userId);
        Assert.Empty(cart.Items);
    }

    [Fact]
    public async Task Subtotal_SumsAcrossMultipleLines()
    {
        var productA = AddProduct(price: 50m);
        var productB = AddProduct(price: 30m);
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = productA.Id, Quantity = 2 }); // 100
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = productB.Id, Quantity = 3 }); // 90

        var cart = await _sut.GetCartAsync(_userId);

        Assert.Equal(190m, cart.Subtotal);
        Assert.Equal(5, cart.TotalItems);
    }

    [Fact]
    public async Task AddItemAsync_DifferentCurrencyThanExistingCartItems_ThrowsBadRequestException()
    {
        var usdProduct = AddProduct(currency: "USD");
        var eurProduct = AddProduct(currency: "EUR");
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = usdProduct.Id, Quantity = 1 });

        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = eurProduct.Id, Quantity = 1 }));

        var cart = await _sut.GetCartAsync(_userId);
        Assert.Single(cart.Items); // the EUR add never went through
    }

    [Fact]
    public async Task AddItemAsync_SameCurrencyAsExistingCartItems_Succeeds()
    {
        var productA = AddProduct(currency: "EUR");
        var productB = AddProduct(currency: "EUR");
        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = productA.Id, Quantity = 1 });

        var cart = await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = productB.Id, Quantity = 1 });

        Assert.Equal(2, cart.Items.Count);
        Assert.Equal("EUR", cart.Currency);
        Assert.All(cart.Items, i => Assert.Equal("EUR", i.Currency));
    }

    [Fact]
    public async Task GetCartAsync_EmptyCart_CurrencyIsNull()
    {
        var cart = await _sut.GetCartAsync(_userId);

        Assert.Null(cart.Currency);
    }

    [Fact]
    public async Task DifferentUsers_HaveIndependentCarts()
    {
        var product = AddProduct();
        var otherUserId = Guid.NewGuid();
        TestDbContextFactory.AddTestUser(_db, otherUserId);

        await _sut.AddItemAsync(_userId, new AddCartItemRequest { ProductId = product.Id, Quantity = 1 });
        var otherCart = await _sut.GetCartAsync(otherUserId);

        Assert.Empty(otherCart.Items);
    }
}
