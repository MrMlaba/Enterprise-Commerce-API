using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.DTOs.Orders;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Application.Mapping;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class OrderService : IOrderService
{
    private readonly IApplicationDbContext _db;

    public OrderService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<OrderDto> CreateOrderAsync(Guid userId, CreateOrderRequest request, string? idempotencyKey, CancellationToken cancellationToken = default)
    {
        // A retried request with the same key returns the order that was already created for it,
        // rather than erroring or creating a second one — see README, Idempotency.
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existingOrder = await _db.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, cancellationToken);

            if (existingOrder is not null)
                return OrderMappings.ToDto(existingOrder);
        }

        var cart = await _db.Carts.FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        var cartItems = cart is null
            ? []
            : await _db.CartItems.Where(ci => ci.CartId == cart.Id).Include(ci => ci.Product).ToListAsync(cancellationToken);

        if (cartItems.Count == 0)
            throw new BadRequestException("Cannot create an order from an empty cart.");

        await using var transaction = await _db.BeginTransactionAsync(cancellationToken);

        var orderItems = new List<OrderItem>();
        decimal subtotal = 0;

        foreach (var cartItem in cartItems)
        {
            var product = cartItem.Product;
            if (product.Status != ProductStatus.Active)
                throw new BadRequestException($"Product '{product.Name}' is no longer available for purchase.");

            var inventoryItem = await ReserveStockAsync(product.Id, product.Sku, cartItem.Quantity, cancellationToken);

            // Server-side price, snapshotted onto the order line — never trust a client-supplied price.
            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                InventoryItemId = inventoryItem.Id,
                ProductName = product.Name,
                Sku = product.Sku,
                UnitPrice = product.Price,
                Quantity = cartItem.Quantity
            });
            subtotal += product.Price * cartItem.Quantity;
        }

        var order = new Order
        {
            UserId = userId,
            OrderNumber = GenerateOrderNumber(),
            Subtotal = subtotal,
            Total = subtotal,
            // CartService.AddItemAsync already guarantees a cart never mixes currencies — every line
            // here shares one, so snapshotting the first is safe (see Order.Currency).
            Currency = cartItems[0].Product.Currency,
            ShippingAddress = new Address(
                request.ShippingAddress.Street,
                request.ShippingAddress.City,
                request.ShippingAddress.State,
                request.ShippingAddress.PostalCode,
                request.ShippingAddress.Country),
            IdempotencyKey = idempotencyKey,
            Items = orderItems
        };

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(cartItems);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetOrderDtoAsync(order.Id, cancellationToken);
    }

    public Task<PagedResult<OrderDto>> GetOrdersAsync(Guid userId, OrderQueryParameters query, CancellationToken cancellationToken = default)
    {
        var orders = _db.Orders.Where(o => o.UserId == userId);

        if (query.Status.HasValue)
            orders = orders.Where(o => o.Status == query.Status.Value);

        return GetPagedOrdersAsync(orders, query.Page, query.PageSize, cancellationToken);
    }

    /// <summary>Manager/Admin only (see OrdersController) — every role otherwise only ever sees its own orders.</summary>
    public Task<PagedResult<OrderDto>> GetAllOrdersAsync(AdminOrderQueryParameters query, CancellationToken cancellationToken = default)
    {
        var orders = _db.Orders.AsQueryable();

        if (query.Status.HasValue)
            orders = orders.Where(o => o.Status == query.Status.Value);

        if (query.UserId.HasValue)
            orders = orders.Where(o => o.UserId == query.UserId.Value);

        return GetPagedOrdersAsync(orders, query.Page, query.PageSize, cancellationToken);
    }

    private async Task<PagedResult<OrderDto>> GetPagedOrdersAsync(IQueryable<Order> orders, int page, int pageSize, CancellationToken cancellationToken)
    {
        orders = orders.OrderByDescending(o => o.CreatedAt);

        // Count and Skip/Take run at the database level — only the resulting page of full Order
        // entities gets materialized (Order.ShippingAddress is a Complex Type, which can't go through
        // a .Select() projection like the other mappings do; see OrderMappings for why).
        var totalItems = await orders.CountAsync(cancellationToken);
        var pageItems = await orders
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(o => o.Items)
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderDto>
        {
            Items = pageItems.Select(OrderMappings.ToDto).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public async Task<OrderDto> GetOrderByIdAsync(Guid orderId, Guid userId, bool isPrivileged, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (!isPrivileged && order.UserId != userId)
            throw new NotFoundException(nameof(Order), orderId);

        return OrderMappings.ToDto(order);
    }

    public async Task<OrderDto> CancelOrderAsync(Guid orderId, Guid userId, bool isPrivileged, CancelOrderRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (!isPrivileged && order.UserId != userId)
            throw new NotFoundException(nameof(Order), orderId);

        // Order.Cancel() itself only blocks Delivered; this is a stricter service-level policy —
        // once goods have shipped, cancellation isn't clean (stock has already been fulfilled), so
        // that needs a return/refund flow instead, not a plain cancel.
        if (order.Status == OrderStatus.Shipped)
            throw new InvalidOrderStateException("Shipped orders cannot be cancelled — process a return/refund instead.");

        order.Cancel(request.Reason);
        await ReleaseReservedStockAsync(order, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return await GetOrderDtoAsync(order.Id, cancellationToken);
    }

    /// <summary>
    /// Runs on a schedule via StaleOrderCancellationService (Infrastructure/BackgroundServices) — an
    /// order that's still Pending long after checkout means payment was never completed, and its
    /// stock reservation would otherwise sit held indefinitely with no other trigger to release it.
    /// </summary>
    public async Task<int> CancelStaleOrdersAsync(TimeSpan olderThan, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTimeOffset.UtcNow - olderThan;
        var staleOrders = await _db.Orders
            .Include(o => o.Items)
            .Where(o => o.Status == OrderStatus.Pending && o.CreatedAt < cutoff)
            .ToListAsync(cancellationToken);

        foreach (var order in staleOrders)
        {
            order.Cancel("Automatically cancelled — payment was not received within the allotted time.");
            await ReleaseReservedStockAsync(order, cancellationToken);
        }

        if (staleOrders.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return staleOrders.Count;
    }

    private async Task ReleaseReservedStockAsync(Order order, CancellationToken cancellationToken)
    {
        foreach (var item in order.Items.Where(i => i.InventoryItemId.HasValue))
        {
            var inventoryItem = await _db.InventoryItems.FirstAsync(i => i.Id == item.InventoryItemId!.Value, cancellationToken);
            inventoryItem.Release(item.Quantity);
        }
    }

    public async Task<OrderDto> ConfirmOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await TransitionAsync(orderId, order => order.Confirm(), cancellationToken);

    public async Task<OrderDto> StartProcessingOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await TransitionAsync(orderId, order => order.StartProcessing(), cancellationToken);

    public async Task<OrderDto> DeliverOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await TransitionAsync(orderId, order => order.Deliver(), cancellationToken);

    public async Task<OrderDto> ShipOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        order.Ship();

        // The reservation becomes a real, permanent stock decrement now that goods are leaving the warehouse.
        foreach (var item in order.Items.Where(i => i.InventoryItemId.HasValue))
        {
            var inventoryItem = await _db.InventoryItems.FirstAsync(i => i.Id == item.InventoryItemId!.Value, cancellationToken);
            var movement = inventoryItem.Fulfill(item.Quantity, relatedOrderId: order.Id);
            // Explicit DbSet.Add, not relying on Movements.Add() alone — see InventoryItem.RecordMovement.
            _db.InventoryMovements.Add(movement);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await GetOrderDtoAsync(order.Id, cancellationToken);
    }

    private async Task<OrderDto> TransitionAsync(Guid orderId, Action<Order> transition, CancellationToken cancellationToken)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        transition(order);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetOrderDtoAsync(order.Id, cancellationToken);
    }

    /// <summary>
    /// Reserves the full requested quantity from a single warehouse (whichever currently has the most
    /// available stock) rather than splitting a line across warehouses. Simpler to reason about and to
    /// correctly release on cancellation — see README, Design Decisions — at the cost of occasionally
    /// rejecting an order that could technically be filled by combining partial stock from several
    /// warehouses.
    /// </summary>
    private async Task<InventoryItem> ReserveStockAsync(Guid productId, string sku, int quantity, CancellationToken cancellationToken)
    {
        var best = await _db.InventoryItems
            .Where(i => i.ProductId == productId)
            .OrderByDescending(i => i.QuantityOnHand - i.QuantityReserved)
            .FirstOrDefaultAsync(cancellationToken);

        if (best is null)
            throw new InsufficientStockException(sku, quantity, 0);

        best.Reserve(quantity); // throws InsufficientStockException itself if this warehouse can't cover it
        return best;
    }

    private static string GenerateOrderNumber() =>
        $"ORD-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private async Task<OrderDto> GetOrderDtoAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstAsync(o => o.Id == orderId, cancellationToken);
        return OrderMappings.ToDto(order);
    }
}
