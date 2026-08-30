using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Domain.ValueObjects;

namespace EnterpriseCommerce.Domain.Entities;

public class Order : BaseEntity
{
    public Guid UserId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;

    /// <summary>Sum of order item line totals. Always computed server-side — never trust a client-supplied total.</summary>
    public decimal Subtotal { get; set; }

    /// <summary>Subtotal plus any future shipping/tax adjustments. Equal to Subtotal today.</summary>
    public decimal Total { get; set; }

    /// <summary>ISO 4217 code, snapshotted from the cart's (single, enforced) currency at checkout — see Product.Currency.</summary>
    public string Currency { get; set; } = Constants.Currencies.Usd;

    public Address ShippingAddress { get; set; } = null!;

    /// <summary>Client-supplied idempotency key (see README, Idempotency) — unique; prevents duplicate order creation on retry.</summary>
    public string? IdempotencyKey { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }

    /// <summary>Concurrency token mapped to PostgreSQL's xmin system column, guarding status transitions from races.</summary>
    public uint RowVersion { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }

    public void Confirm()
    {
        EnsureCurrentStatusIs(OrderStatus.Pending, OrderStatus.Confirmed);
        Status = OrderStatus.Confirmed;
    }

    public void StartProcessing()
    {
        EnsureCurrentStatusIs(OrderStatus.Confirmed, OrderStatus.Processing);
        Status = OrderStatus.Processing;
    }

    public void Ship()
    {
        EnsureCurrentStatusIs(OrderStatus.Processing, OrderStatus.Shipped);
        Status = OrderStatus.Shipped;
    }

    public void Deliver()
    {
        EnsureCurrentStatusIs(OrderStatus.Shipped, OrderStatus.Delivered);
        Status = OrderStatus.Delivered;
    }

    /// <summary>Cancels the order. Allowed from any status except Delivered, Cancelled, or Refunded.</summary>
    public void Cancel(string? reason)
    {
        if (Status is OrderStatus.Delivered)
            throw new InvalidOrderStateException("A delivered order cannot be cancelled.");
        if (Status is OrderStatus.Cancelled or OrderStatus.Refunded)
            throw new InvalidOrderStateException($"Order is already {Status} and cannot be cancelled again.");

        Status = OrderStatus.Cancelled;
        CancelledAt = DateTimeOffset.UtcNow;
        CancellationReason = reason;
    }

    /// <summary>Refunds a concluded order. Allowed only once the order is Delivered or Cancelled.</summary>
    public void Refund()
    {
        if (Status is not (OrderStatus.Delivered or OrderStatus.Cancelled))
            throw new InvalidOrderStateException($"Cannot refund an order in status '{Status}'.");

        Status = OrderStatus.Refunded;
    }

    private void EnsureCurrentStatusIs(OrderStatus expectedCurrent, OrderStatus attemptedNext)
    {
        if (Status != expectedCurrent)
        {
            throw new InvalidOrderStateException(
                $"Cannot move order from '{Status}' to '{attemptedNext}'; expected current status '{expectedCurrent}'.");
        }
    }
}
