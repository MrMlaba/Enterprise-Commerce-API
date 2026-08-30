using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.DTOs.Orders;

namespace EnterpriseCommerce.Application.Interfaces;

public interface IOrderService
{
    /// <summary>Checks out the user's current cart into a new order inside a database transaction: validates stock, reserves it, snapshots prices, and clears the cart.</summary>
    Task<OrderDto> CreateOrderAsync(Guid userId, CreateOrderRequest request, string? idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>Lists the given user's own orders — always scoped to them, regardless of role. See GetAllOrdersAsync for the Manager/Admin view across every customer.</summary>
    Task<PagedResult<OrderDto>> GetOrdersAsync(Guid userId, OrderQueryParameters query, CancellationToken cancellationToken = default);

    /// <summary>Manager/Admin only (enforced by OrdersController's policy, not here) — every customer's orders, optionally narrowed to one by UserId.</summary>
    Task<PagedResult<OrderDto>> GetAllOrdersAsync(AdminOrderQueryParameters query, CancellationToken cancellationToken = default);

    /// <summary>Customers may only fetch their own orders (404, not 403, if it's someone else's — avoids confirming the order exists); Admin/Manager may fetch any.</summary>
    Task<OrderDto> GetOrderByIdAsync(Guid orderId, Guid userId, bool isPrivileged, CancellationToken cancellationToken = default);

    /// <summary>Same ownership rule as GetOrderByIdAsync. Releases the order's stock reservation unless it has already shipped.</summary>
    Task<OrderDto> CancelOrderAsync(Guid orderId, Guid userId, bool isPrivileged, CancelOrderRequest request, CancellationToken cancellationToken = default);

    Task<OrderDto> ConfirmOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<OrderDto> StartProcessingOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Converts the reservation into an actual stock decrement (InventoryItem.Fulfill) for every line.</summary>
    Task<OrderDto> ShipOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<OrderDto> DeliverOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Automatically cancels every order still Pending after olderThan has elapsed since it was
    /// created — abandoned checkouts that were never paid — releasing each line's stock reservation
    /// the same way a manual cancellation does. Returns the number of orders cancelled.
    /// </summary>
    Task<int> CancelStaleOrdersAsync(TimeSpan olderThan, CancellationToken cancellationToken = default);
}
