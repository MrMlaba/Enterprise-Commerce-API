using EnterpriseCommerce.Application.DTOs.Orders;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class PaymentServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly TestPaymentGateway _gateway = new();
    private readonly PaymentService _sut;
    private readonly OrderService _orderService;
    private readonly Category _category = new() { Name = "Electronics", Slug = "electronics" };
    private readonly Warehouse _warehouse = new() { Name = "Main", Code = "WH1" };
    private readonly Guid _userId = Guid.NewGuid();

    public PaymentServiceTests()
    {
        _sut = new PaymentService(_db, _gateway);
        _orderService = new OrderService(_db);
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

    private async Task<OrderDto> CreateOrderAsync(decimal price = 100m, int quantity = 2)
    {
        var product = new Product { Name = "Widget", Description = "d", Sku = Guid.NewGuid().ToString("N")[..12], Price = price, CategoryId = _category.Id, Status = ProductStatus.Active };
        _db.Products.Add(product);
        _db.SaveChanges();

        var item = new InventoryItem { ProductId = product.Id, WarehouseId = _warehouse.Id };
        item.Receive(10, StockMovementType.Purchase);
        _db.InventoryItems.Add(item);
        _db.SaveChanges();

        var cart = new Cart { UserId = _userId };
        _db.Carts.Add(cart);
        _db.SaveChanges();
        _db.CartItems.Add(new CartItem(cart.Id, product.Id, quantity));
        _db.SaveChanges();

        return await _orderService.CreateOrderAsync(_userId, new CreateOrderRequest { ShippingAddress = AnyAddress() }, null);
    }

    [Fact]
    public async Task CreatePaymentAsync_Success_CreatesPayment_ConfirmsOrder()
    {
        var order = await CreateOrderAsync(price: 50m, quantity: 2);
        _gateway.ShouldSucceed = true;

        var payment = await _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false);

        Assert.Equal(PaymentStatus.Successful, payment.Status);
        Assert.Equal(100m, payment.Amount); // order.Total, never client-supplied
        Assert.NotNull(payment.ProviderReference);
        Assert.NotNull(payment.ProcessedAt);

        var confirmedOrder = await _orderService.GetOrderByIdAsync(order.Id, _userId, isPrivileged: false);
        Assert.Equal(OrderStatus.Confirmed, confirmedOrder.Status);
    }

    [Fact]
    public async Task CreatePaymentAsync_GatewayFails_SetsFailedStatus_OrderStaysPending()
    {
        var order = await CreateOrderAsync();
        _gateway.ShouldSucceed = false;

        var payment = await _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false);

        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Equal("Card declined", payment.FailureReason);

        var stillPendingOrder = await _orderService.GetOrderByIdAsync(order.Id, _userId, isPrivileged: false);
        Assert.Equal(OrderStatus.Pending, stillPendingOrder.Status);
    }

    [Fact]
    public async Task CreatePaymentAsync_RetryAfterFailure_ReusesSamePaymentRow()
    {
        var order = await CreateOrderAsync();
        _gateway.ShouldSucceed = false;
        var failed = await _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false);

        _gateway.ShouldSucceed = true;
        var retried = await _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false);

        Assert.Equal(failed.Id, retried.Id); // same row, not a second Payment
        Assert.Equal(PaymentStatus.Successful, retried.Status);
        Assert.Single(_db.Payments.Where(p => p.OrderId == order.Id));
    }

    [Fact]
    public async Task CreatePaymentAsync_AlreadySuccessfullyPaid_ThrowsDuplicateResourceException()
    {
        var order = await CreateOrderAsync();
        await _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false);

        await Assert.ThrowsAsync<DuplicateResourceException>(
            () => _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false));
    }

    [Fact]
    public async Task CreatePaymentAsync_CancelledOrder_ThrowsBadRequestException()
    {
        var order = await CreateOrderAsync();
        await _orderService.CancelOrderAsync(order.Id, _userId, isPrivileged: false, new CancelOrderRequest());

        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false));
    }

    [Fact]
    public async Task CreatePaymentAsync_NonExistentOrder_ThrowsNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.CreatePaymentAsync(Guid.NewGuid(), _userId, isPrivileged: false));
    }

    [Fact]
    public async Task CreatePaymentAsync_NonOwnerNonPrivileged_ThrowsNotFoundException()
    {
        var order = await CreateOrderAsync();

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.CreatePaymentAsync(order.Id, Guid.NewGuid(), isPrivileged: false));
    }

    [Fact]
    public async Task GetPaymentByIdAsync_Owner_Succeeds()
    {
        var order = await CreateOrderAsync();
        var payment = await _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false);

        var result = await _sut.GetPaymentByIdAsync(payment.Id, _userId, isPrivileged: false);

        Assert.Equal(payment.Id, result.Id);
    }

    [Fact]
    public async Task GetPaymentByIdAsync_NonOwnerNonPrivileged_ThrowsNotFoundException()
    {
        var order = await CreateOrderAsync();
        var payment = await _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.GetPaymentByIdAsync(payment.Id, Guid.NewGuid(), isPrivileged: false));
    }

    [Fact]
    public async Task GetPaymentByIdAsync_PrivilegedUser_CanAccessAny()
    {
        var order = await CreateOrderAsync();
        var payment = await _sut.CreatePaymentAsync(order.Id, _userId, isPrivileged: false);

        var result = await _sut.GetPaymentByIdAsync(payment.Id, Guid.NewGuid(), isPrivileged: true);

        Assert.Equal(payment.Id, result.Id);
    }
}
