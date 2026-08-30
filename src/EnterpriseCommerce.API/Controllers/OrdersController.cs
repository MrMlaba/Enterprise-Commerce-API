using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.DTOs.Orders;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseCommerce.API.Controllers;

[Authorize]
public class OrdersController : ApiControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ICurrentUserService _currentUser;

    public OrdersController(IOrderService orderService, ICurrentUserService currentUser)
    {
        _orderService = orderService;
        _currentUser = currentUser;
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> CreateOrder(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        Request.Headers.TryGetValue("Idempotency-Key", out var idempotencyKeyValues);
        var idempotencyKey = idempotencyKeyValues.FirstOrDefault();

        var order = await _orderService.CreateOrderAsync(UserId, request, idempotencyKey, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, order);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderDto>>> GetOrders([FromQuery] OrderQueryParameters query, CancellationToken cancellationToken) =>
        Ok(await _orderService.GetOrdersAsync(UserId, query, cancellationToken));

    // Route-wise "all" never collides with "{id:guid}" below — "all" doesn't satisfy the guid
    // constraint, so routing disambiguates the two without any special ordering required.
    [HttpGet("all")]
    [Authorize(Policy = "ManagerOrAdmin")]
    public async Task<ActionResult<PagedResult<OrderDto>>> GetAllOrders([FromQuery] AdminOrderQueryParameters query, CancellationToken cancellationToken) =>
        Ok(await _orderService.GetAllOrdersAsync(query, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> GetOrder(Guid id, CancellationToken cancellationToken) =>
        Ok(await _orderService.GetOrderByIdAsync(id, UserId, IsPrivileged, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<OrderDto>> CancelOrder(Guid id, CancelOrderRequest request, CancellationToken cancellationToken) =>
        Ok(await _orderService.CancelOrderAsync(id, UserId, IsPrivileged, request, cancellationToken));

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = "ManagerOrAdmin")]
    public async Task<ActionResult<OrderDto>> ConfirmOrder(Guid id, CancellationToken cancellationToken) =>
        Ok(await _orderService.ConfirmOrderAsync(id, cancellationToken));

    [HttpPost("{id:guid}/process")]
    [Authorize(Policy = "ManagerOrAdmin")]
    public async Task<ActionResult<OrderDto>> ProcessOrder(Guid id, CancellationToken cancellationToken) =>
        Ok(await _orderService.StartProcessingOrderAsync(id, cancellationToken));

    [HttpPost("{id:guid}/ship")]
    [Authorize(Policy = "ManagerOrAdmin")]
    public async Task<ActionResult<OrderDto>> ShipOrder(Guid id, CancellationToken cancellationToken) =>
        Ok(await _orderService.ShipOrderAsync(id, cancellationToken));

    [HttpPost("{id:guid}/deliver")]
    [Authorize(Policy = "ManagerOrAdmin")]
    public async Task<ActionResult<OrderDto>> DeliverOrder(Guid id, CancellationToken cancellationToken) =>
        Ok(await _orderService.DeliverOrderAsync(id, cancellationToken));

    private Guid UserId => _currentUser.UserId!.Value;
    private bool IsPrivileged => _currentUser.IsInRole(Roles.Admin) || _currentUser.IsInRole(Roles.Manager);
}
