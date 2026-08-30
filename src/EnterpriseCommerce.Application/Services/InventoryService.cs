using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.DTOs.Inventory;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Application.Mapping;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class InventoryService : IInventoryService
{
    private readonly IApplicationDbContext _db;

    public InventoryService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<InventoryItemDto>> GetPagedAsync(InventoryQueryParameters query, CancellationToken cancellationToken = default)
    {
        var items = _db.InventoryItems.OrderBy(i => i.Product.Sku).ThenBy(i => i.Warehouse.Name).Select(InventoryMappings.ToItemDto);
        return await PagedResult<InventoryItemDto>.CreateAsync(items, query.Page, query.PageSize, cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryItemDto>> GetByProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var productExists = await _db.Products.AnyAsync(p => p.Id == productId, cancellationToken);
        if (!productExists)
            throw new NotFoundException(nameof(Product), productId);

        return await _db.InventoryItems
            .Where(i => i.ProductId == productId)
            .OrderBy(i => i.Warehouse.Name)
            .Select(InventoryMappings.ToItemDto)
            .ToListAsync(cancellationToken);
    }

    public async Task<InventoryItemDto> AdjustAsync(AdjustInventoryRequest request, Guid performedByUserId, CancellationToken cancellationToken = default)
    {
        var productExists = await _db.Products.AnyAsync(p => p.Id == request.ProductId, cancellationToken);
        if (!productExists)
            throw new NotFoundException(nameof(Product), request.ProductId);

        var warehouseExists = await _db.Warehouses.AnyAsync(w => w.Id == request.WarehouseId, cancellationToken);
        if (!warehouseExists)
            throw new NotFoundException(nameof(Warehouse), request.WarehouseId);

        var item = await GetOrCreateInventoryItemAsync(request.ProductId, request.WarehouseId, cancellationToken);
        var movement = item.Adjust(request.QuantityChange, request.Reason, performedByUserId);
        // Explicit DbSet.Add, not relying on Movements.Add() alone — see InventoryItem.RecordMovement.
        _db.InventoryMovements.Add(movement);

        await _db.SaveChangesAsync(cancellationToken);

        return await _db.InventoryItems.Where(i => i.Id == item.Id).Select(InventoryMappings.ToItemDto).FirstAsync(cancellationToken);
    }

    public async Task TransferAsync(TransferInventoryRequest request, Guid performedByUserId, CancellationToken cancellationToken = default)
    {
        if (request.SourceWarehouseId == request.DestinationWarehouseId)
            throw new BadRequestException("Source and destination warehouses must be different.");

        var source = await _db.InventoryItems
            .FirstOrDefaultAsync(i => i.ProductId == request.ProductId && i.WarehouseId == request.SourceWarehouseId, cancellationToken)
            ?? throw new NotFoundException(nameof(InventoryItem), $"{request.ProductId}@{request.SourceWarehouseId}");

        var destinationExists = await _db.Warehouses.AnyAsync(w => w.Id == request.DestinationWarehouseId, cancellationToken);
        if (!destinationExists)
            throw new NotFoundException(nameof(Warehouse), request.DestinationWarehouseId);

        // GetOrCreateInventoryItemAsync persists a brand-new destination item immediately (it needs
        // to, to get a queryable row) — without a transaction around the rest of this method too, an
        // InsufficientStockException from TransferOut below would leave that empty destination item
        // behind despite the transfer as a whole having failed. Caught by a test that checked for
        // exactly this.
        await using var transaction = await _db.BeginTransactionAsync(cancellationToken);

        var destination = await GetOrCreateInventoryItemAsync(request.ProductId, request.DestinationWarehouseId, cancellationToken);

        var transferGroupId = Guid.NewGuid();
        var outMovement = source.TransferOut(request.Quantity, transferGroupId, performedByUserId);
        var inMovement = destination.TransferIn(request.Quantity, transferGroupId, performedByUserId);
        // Explicit DbSet.Add, not relying on Movements.Add() alone — see InventoryItem.RecordMovement.
        _db.InventoryMovements.AddRange(outMovement, inMovement);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PagedResult<InventoryMovementDto>> GetMovementsAsync(InventoryMovementQueryParameters query, CancellationToken cancellationToken = default)
    {
        var movements = _db.InventoryMovements.AsQueryable();

        if (query.ProductId.HasValue)
            movements = movements.Where(m => m.InventoryItem.ProductId == query.ProductId.Value);

        if (query.WarehouseId.HasValue)
            movements = movements.Where(m => m.InventoryItem.WarehouseId == query.WarehouseId.Value);

        movements = movements.OrderByDescending(m => m.OccurredAt);

        var projected = movements.Select(InventoryMappings.ToMovementDto);
        return await PagedResult<InventoryMovementDto>.CreateAsync(projected, query.Page, query.PageSize, cancellationToken);
    }

    private async Task<InventoryItem> GetOrCreateInventoryItemAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken)
    {
        var item = await _db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId && i.WarehouseId == warehouseId, cancellationToken);
        if (item is not null)
            return item;

        item = new InventoryItem { ProductId = productId, WarehouseId = warehouseId };
        _db.InventoryItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken);
        return item;
    }
}
