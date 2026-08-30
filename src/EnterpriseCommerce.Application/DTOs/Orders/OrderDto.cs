using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Orders;

public class OrderDto
{
    public Guid Id { get; init; }

    /// <summary>The customer who placed this order — only meaningful to a Manager/Admin viewing GET /orders/all; a customer's own GET /orders is already scoped to themselves. No customer email/name here: Domain/Application deliberately never reference Identity (see README, Design Decisions) — just the bare id.</summary>
    public Guid UserId { get; init; }

    public string OrderNumber { get; init; } = string.Empty;
    public OrderStatus Status { get; init; }
    public decimal Subtotal { get; init; }
    public decimal Total { get; init; }
    public string Currency { get; init; } = string.Empty;
    public AddressDto ShippingAddress { get; init; } = null!;
    public IReadOnlyList<OrderItemDto> Items { get; init; } = [];
    public DateTimeOffset? CancelledAt { get; init; }
    public string? CancellationReason { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public class OrderItemDto
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal LineTotal { get; init; }
}
