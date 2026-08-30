using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Orders;

// Validated by OrderQueryParametersValidator (Application/Validators/Orders).
public class OrderQueryParameters
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public OrderStatus? Status { get; init; }
}

// Backs GET /orders/all (Manager/Admin only) — everything OrderQueryParameters has, plus an optional
// UserId so a Manager can narrow to one customer's orders. Kept as its own type rather than adding
// UserId to OrderQueryParameters itself: that one also backs the customer-facing GET /orders, where a
// UserId field would be meaningless (that endpoint always scopes to the caller) and easy to mistake
// for something it isn't. Validated by AdminOrderQueryParametersValidator (Application/Validators/Orders).
public class AdminOrderQueryParameters
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public OrderStatus? Status { get; init; }
    public Guid? UserId { get; init; }
}
