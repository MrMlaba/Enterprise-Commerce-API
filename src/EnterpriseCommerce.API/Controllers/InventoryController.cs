using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.DTOs.Inventory;
using EnterpriseCommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseCommerce.API.Controllers;

[Authorize(Policy = "ManagerOrAdmin")]
public class InventoryController : ApiControllerBase
{
    private readonly IInventoryService _inventoryService;
    private readonly ICurrentUserService _currentUser;

    public InventoryController(IInventoryService inventoryService, ICurrentUserService currentUser)
    {
        _inventoryService = inventoryService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<InventoryItemDto>>> GetInventory(
        [FromQuery] InventoryQueryParameters query, CancellationToken cancellationToken) =>
        Ok(await _inventoryService.GetPagedAsync(query, cancellationToken));

    [HttpGet("{productId:guid}")]
    public async Task<ActionResult<IReadOnlyList<InventoryItemDto>>> GetInventoryForProduct(Guid productId, CancellationToken cancellationToken) =>
        Ok(await _inventoryService.GetByProductAsync(productId, cancellationToken));

    [HttpPost("adjust")]
    public async Task<ActionResult<InventoryItemDto>> Adjust(AdjustInventoryRequest request, CancellationToken cancellationToken) =>
        Ok(await _inventoryService.AdjustAsync(request, UserId, cancellationToken));

    [HttpPost("transfer")]
    public async Task<IActionResult> Transfer(TransferInventoryRequest request, CancellationToken cancellationToken)
    {
        await _inventoryService.TransferAsync(request, UserId, cancellationToken);
        return NoContent();
    }

    [HttpGet("movements")]
    public async Task<ActionResult<PagedResult<InventoryMovementDto>>> GetMovements(
        [FromQuery] InventoryMovementQueryParameters query, CancellationToken cancellationToken) =>
        Ok(await _inventoryService.GetMovementsAsync(query, cancellationToken));

    private Guid UserId => _currentUser.UserId!.Value;
}
