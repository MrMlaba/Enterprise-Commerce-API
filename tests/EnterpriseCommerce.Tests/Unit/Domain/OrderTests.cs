using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Domain.ValueObjects;

namespace EnterpriseCommerce.Tests.Unit.Domain;

public class OrderTests
{
    private static Order CreateOrder() => new()
    {
        UserId = Guid.NewGuid(),
        OrderNumber = "ORD-0001",
        ShippingAddress = new Address("1 Main St", "Cape Town", "Western Cape", "8001", "South Africa"),
        Subtotal = 100m,
        Total = 100m
    };

    [Fact]
    public void NewOrder_StartsAsPending()
    {
        var order = CreateOrder();

        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void FullLifecycle_ConfirmProcessingShipDeliver_Succeeds()
    {
        var order = CreateOrder();

        order.Confirm();
        order.StartProcessing();
        order.Ship();
        order.Deliver();

        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Fact]
    public void Ship_BeforeConfirm_Throws()
    {
        var order = CreateOrder();

        Assert.Throws<InvalidOrderStateException>(() => order.Ship());
    }

    [Fact]
    public void Cancel_FromPending_Succeeds()
    {
        var order = CreateOrder();

        order.Cancel("Customer changed their mind");

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.NotNull(order.CancelledAt);
        Assert.Equal("Customer changed their mind", order.CancellationReason);
    }

    [Fact]
    public void Cancel_DeliveredOrder_Throws()
    {
        var order = CreateOrder();
        order.Confirm();
        order.StartProcessing();
        order.Ship();
        order.Deliver();

        Assert.Throws<InvalidOrderStateException>(() => order.Cancel("too late"));
    }

    [Fact]
    public void Cancel_AlreadyCancelledOrder_Throws()
    {
        var order = CreateOrder();
        order.Cancel("first cancel");

        Assert.Throws<InvalidOrderStateException>(() => order.Cancel("second cancel"));
    }

    [Fact]
    public void Refund_DeliveredOrder_Succeeds()
    {
        var order = CreateOrder();
        order.Confirm();
        order.StartProcessing();
        order.Ship();
        order.Deliver();

        order.Refund();

        Assert.Equal(OrderStatus.Refunded, order.Status);
    }

    [Fact]
    public void Refund_PendingOrder_Throws()
    {
        var order = CreateOrder();

        Assert.Throws<InvalidOrderStateException>(() => order.Refund());
    }
}
