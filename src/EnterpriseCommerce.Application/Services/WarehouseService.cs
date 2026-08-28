using EnterpriseCommerce.Application.DTOs.Inventory;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Application.Mapping;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class WarehouseService : IWarehouseService
{
    private readonly IApplicationDbContext _db;

    public WarehouseService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<WarehouseDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _db.Warehouses.OrderBy(w => w.Name).Select(InventoryMappings.ToWarehouseDto).ToListAsync(cancellationToken);

    public async Task<WarehouseDto> CreateAsync(CreateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var codeTaken = await _db.Warehouses.AnyAsync(w => w.Code == request.Code, cancellationToken);
        if (codeTaken)
            throw new DuplicateResourceException($"A warehouse with code '{request.Code}' already exists.");

        var warehouse = new Warehouse
        {
            Name = request.Name,
            Code = request.Code,
            Address = request.Address
        };

        _db.Warehouses.Add(warehouse);
        await _db.SaveChangesAsync(cancellationToken);

        return new WarehouseDto
        {
            Id = warehouse.Id,
            Name = warehouse.Name,
            Code = warehouse.Code,
            Address = warehouse.Address,
            IsActive = warehouse.IsActive
        };
    }
}
