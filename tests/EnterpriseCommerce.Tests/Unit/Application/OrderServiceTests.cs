using EnterpriseCommerce.Application.DTOs.Orders;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class OrderServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly OrderService _sut;
    private readonly Category _category = new() { Name = "Electronics", Slug = "electronics" };
    private readonly Warehouse _warehouse = new() { Name = "Main", Code = "WH1" };
    private readonly Guid _userId = Guid.NewGuid();

    public OrderServiceTests()
    {
        _sut = new OrderService(_db);
        TestDbContextFactory.AddTestUser(_db, _userId);
        _db.Categories.Add(_category);
        _db.Warehouses.Add(_warehouse);
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private static AddressRequest AnyAddress() => new()
    {
        Street = "1 Main St",
        City = "Cape Town",
        State = "Western Cape",
        PostalCode = "8001",
        Country = "South Africa"
    };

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
            var item = new InventoryItem { ProductId = product.Id, WarehouseId = _warehouse.Id };
            item.Receive(stockOnHand, StockMovementType.Purchase);
            _db.InventoryItems.Add(item);
            _db.SaveChanges();
        }

        return product;
    }

    private void AddToCart(Product product, int quantity, Guid? userId = null)
    {
        var targetUserId = userId ?? _userId;
        var cart = _db.Carts.FirstOrDefault(c => c.UserId == targetUserId);
        if (cart is null)
        {
            cart = new Cart { UserId = targetUserId };
            _db.Carts.Add(cart);
            _db.SaveChanges();
        }

        _db.CartItems.Add(new CartItem(cart.Id, product.Id, quantity));
        _db.SaveChanges();
    }

    [Fact]
    public async Task CreateOrderAsync_EmptyCart_ThrowsBadRequestException()
    {
        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null));
    }

    [Fact]
    public async Task CreateOrderAsync_ValidCart_CreatesOrder_ReservesStock_ClearsCart()
    {
        var product = AddProduct(price: 50m, stockOnHand: 10);
        AddToCart(product, 3);

        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(150m, order.Subtotal);
        Assert.Equal(150m, order.Total);
        Assert.Equal("USD", order.Currency);
        var line = Assert.Single(order.Items);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(50m, line.UnitPrice);
        Assert.StartsWith("ORD-", order.OrderNumber);

        var inventoryItem = _db.InventoryItems.Single(i => i.ProductId == product.Id);
        Assert.Equal(3, inventoryItem.QuantityReserved);
        Assert.Equal(10, inventoryItem.QuantityOnHand); // unchanged until shipped

        Assert.Empty(_db.CartItems.Where(ci => ci.ProductId == product.Id));
    }

    [Fact]
    public async Task CreateOrderAsync_NonUsdCartCurrency_SnapshotsCurrencyOntoOrder()
    {
        var product = AddProduct(price: 50m, stockOnHand: 10, currency: "EUR");
        AddToCart(product, 2);

        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        Assert.Equal("EUR", order.Currency);
    }

    [Fact]
    public async Task CreateOrderAsync_InsufficientStock_ThrowsInsufficientStockException_DoesNotCreateOrder()
    {
        var product = AddProduct(stockOnHand: 2);
        AddToCart(product, 5);

        await Assert.ThrowsAsync<InsufficientStockException>(
            () => _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null));

        Assert.Empty(_db.Orders);
        var inventoryItem = _db.InventoryItems.Single(i => i.ProductId == product.Id);
        Assert.Equal(0, inventoryItem.QuantityReserved); // no partial reservation left behind
    }

    [Fact]
    public async Task CreateOrderAsync_DiscontinuedProductInCart_ThrowsBadRequestException()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        product.Status = ProductStatus.Discontinued;
        _db.SaveChanges();

        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null));
    }

    [Fact]
    public async Task CreateOrderAsync_PriceIsSnapshotted_NotAffectedByLaterPriceChange()
    {
        var product = AddProduct(price: 100m, stockOnHand: 10);
        AddToCart(product, 1);

        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        product.Price = 999m;
        _db.SaveChanges();

        var reFetched = await _sut.GetOrderByIdAsync(order.Id, _userId, isPrivileged: false);
        Assert.Equal(100m, reFetched.Items.Single().UnitPrice);
    }

    [Fact]
    public async Task CreateOrderAsync_DuplicateIdempotencyKey_ReturnsSameOrder_DoesNotCreateSecondOrder()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 2);
        const string idempotencyKey = "test-key-123";

        var first = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, idempotencyKey);

        // Simulate a retried request: cart would normally be empty now, but even if it weren't,
        // the idempotency key should short-circuit before any cart/stock logic runs again.
        var second = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, idempotencyKey);

        Assert.Equal(first.Id, second.Id);
        Assert.Single(_db.Orders);
    }

    [Fact]
    public async Task GetOrdersAsync_ReturnsOnlyCallingUsersOrders()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        var otherUserId = Guid.NewGuid();
        var otherOrders = await _sut.GetOrdersAsync(otherUserId, new OrderQueryParameters());

        Assert.Empty(otherOrders.Items);
    }

    [Fact]
    public async Task GetAllOrdersAsync_ReturnsOrdersAcrossEveryUser()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var mine = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        var otherUserId = Guid.NewGuid();
        TestDbContextFactory.AddTestUser(_db, otherUserId);
        AddToCart(product, 1, otherUserId);
        var theirs = await _sut.CreateOrderAsync(otherUserId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        var all = await _sut.GetAllOrdersAsync(new AdminOrderQueryParameters());

        Assert.Equal(2, all.TotalItems);
        Assert.Contains(all.Items, o => o.Id == mine.Id && o.UserId == _userId);
        Assert.Contains(all.Items, o => o.Id == theirs.Id && o.UserId == otherUserId);
    }

    [Fact]
    public async Task GetAllOrdersAsync_FiltersByUserId()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        var otherUserId = Guid.NewGuid();
        TestDbContextFactory.AddTestUser(_db, otherUserId);
        AddToCart(product, 1, otherUserId);
        await _sut.CreateOrderAsync(otherUserId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        var filtered = await _sut.GetAllOrdersAsync(new AdminOrderQueryParameters { UserId = otherUserId });

        var order = Assert.Single(filtered.Items);
        Assert.Equal(otherUserId, order.UserId);
    }

    [Fact]
    public async Task GetAllOrdersAsync_FiltersByStatus()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var pending = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);
        await _sut.ConfirmOrderAsync(pending.Id);

        var confirmedOnly = await _sut.GetAllOrdersAsync(new AdminOrderQueryParameters { Status = OrderStatus.Confirmed });
        var pendingOnly = await _sut.GetAllOrdersAsync(new AdminOrderQueryParameters { Status = OrderStatus.Pending });

        Assert.Single(confirmedOnly.Items);
        Assert.Empty(pendingOnly.Items);
    }

    [Fact]
    public async Task GetOrderByIdAsync_NonOwnerNonPrivileged_ThrowsNotFoundException()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.GetOrderByIdAsync(order.Id, Guid.NewGuid(), isPrivileged: false));
    }

    [Fact]
    public async Task GetOrderByIdAsync_PrivilegedUser_CanAccessAnyOrder()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        var result = await _sut.GetOrderByIdAsync(order.Id, Guid.NewGuid(), isPrivileged: true);

        Assert.Equal(order.Id, result.Id);
    }

    [Fact]
    public async Task CancelOrderAsync_PendingOrder_CancelsAndReleasesStock()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 4);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        var cancelled = await _sut.CancelOrderAsync(order.Id, _userId, isPrivileged: false, new CancelOrderRequest { Reason = "changed my mind" });

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        var inventoryItem = _db.InventoryItems.Single(i => i.ProductId == product.Id);
        Assert.Equal(0, inventoryItem.QuantityReserved);
        Assert.Equal(10, inventoryItem.QuantityOnHand);
    }

    [Fact]
    public async Task CancelOrderAsync_NonOwnerNonPrivileged_ThrowsNotFoundException()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.CancelOrderAsync(order.Id, Guid.NewGuid(), isPrivileged: false, new CancelOrderRequest()));
    }

    [Fact]
    public async Task CancelOrderAsync_ShippedOrder_ThrowsInvalidOrderStateException()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);
        await _sut.ConfirmOrderAsync(order.Id);
        await _sut.StartProcessingOrderAsync(order.Id);
        await _sut.ShipOrderAsync(order.Id);

        await Assert.ThrowsAsync<InvalidOrderStateException>(
            () => _sut.CancelOrderAsync(order.Id, _userId, isPrivileged: false, new CancelOrderRequest()));
    }

    [Fact]
    public async Task FullLifecycle_ConfirmProcessShip_FulfillsStock()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 4);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        await _sut.ConfirmOrderAsync(order.Id);
        await _sut.StartProcessingOrderAsync(order.Id);
        var shipped = await _sut.ShipOrderAsync(order.Id);
        var delivered = await _sut.DeliverOrderAsync(order.Id);

        Assert.Equal(OrderStatus.Shipped, shipped.Status);
        Assert.Equal(OrderStatus.Delivered, delivered.Status);

        var inventoryItem = _db.InventoryItems.Single(i => i.ProductId == product.Id);
        Assert.Equal(6, inventoryItem.QuantityOnHand); // 10 - 4, actually decremented on ship
        Assert.Equal(0, inventoryItem.QuantityReserved); // reservation converted, not just released
    }

    [Fact]
    public async Task CancelOrderAsync_DeliveredOrder_ThrowsInvalidOrderStateException()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);
        await _sut.ConfirmOrderAsync(order.Id);
        await _sut.StartProcessingOrderAsync(order.Id);
        await _sut.ShipOrderAsync(order.Id);
        await _sut.DeliverOrderAsync(order.Id);

        await Assert.ThrowsAsync<InvalidOrderStateException>(
            () => _sut.CancelOrderAsync(order.Id, _userId, isPrivileged: true, new CancelOrderRequest()));
    }

    [Fact]
    public async Task CancelStaleOrdersAsync_OldPendingOrder_CancelsAndReleasesStock()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 4);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);
        SetCreatedAt(order.Id, DateTimeOffset.UtcNow.AddMinutes(-45));

        var cancelledCount = await _sut.CancelStaleOrdersAsync(TimeSpan.FromMinutes(30));

        Assert.Equal(1, cancelledCount);
        var reFetched = await _sut.GetOrderByIdAsync(order.Id, _userId, isPrivileged: false);
        Assert.Equal(OrderStatus.Cancelled, reFetched.Status);
        var inventoryItem = _db.InventoryItems.Single(i => i.ProductId == product.Id);
        Assert.Equal(0, inventoryItem.QuantityReserved);
    }

    [Fact]
    public async Task CancelStaleOrdersAsync_RecentPendingOrder_LeavesItUntouched()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);

        var cancelledCount = await _sut.CancelStaleOrdersAsync(TimeSpan.FromMinutes(30));

        Assert.Equal(0, cancelledCount);
        var reFetched = await _sut.GetOrderByIdAsync(order.Id, _userId, isPrivileged: false);
        Assert.Equal(OrderStatus.Pending, reFetched.Status);
    }

    [Fact]
    public async Task CancelStaleOrdersAsync_OldButAlreadyConfirmedOrder_LeavesItUntouched()
    {
        var product = AddProduct(stockOnHand: 10);
        AddToCart(product, 1);
        var order = await _sut.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);
        await _sut.ConfirmOrderAsync(order.Id);
        SetCreatedAt(order.Id, DateTimeOffset.UtcNow.AddMinutes(-45));

        var cancelledCount = await _sut.CancelStaleOrdersAsync(TimeSpan.FromMinutes(30));

        Assert.Equal(0, cancelledCount);
        var reFetched = await _sut.GetOrderByIdAsync(order.Id, _userId, isPrivileged: false);
        Assert.Equal(OrderStatus.Confirmed, reFetched.Status);
    }

    private void SetCreatedAt(Guid orderId, DateTimeOffset createdAt)
    {
        var order = _db.Orders.Single(o => o.Id == orderId);
        order.CreatedAt = createdAt;
        _db.SaveChanges();
    }
}
