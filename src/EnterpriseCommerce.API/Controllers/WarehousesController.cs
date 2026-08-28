using EnterpriseCommerce.Application.DTOs.Inventory;
using EnterpriseCommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseCommerce.API.Controllers;

[Authorize(Policy = "ManagerOrAdmin")]
public class WarehousesController : ApiControllerBase
{
    private readonly IWarehouseService _warehouseService;

    public WarehousesController(IWarehouseService warehouseService)
    {
        _warehouseService = warehouseService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarehouseDto>>> GetWarehouses(CancellationToken cancellationToken) =>
        Ok(await _warehouseService.GetAllAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<WarehouseDto>> CreateWarehouse(CreateWarehouseRequest request, CancellationToken cancellationToken)
    {
        var warehouse = await _warehouseService.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, warehouse);
    }
}
