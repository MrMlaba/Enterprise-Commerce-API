using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.DTOs.Inventory;

namespace EnterpriseCommerce.Application.Interfaces;

public interface IInventoryService
{
    Task<PagedResult<InventoryItemDto>> GetPagedAsync(InventoryQueryParameters query, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryItemDto>> GetByProductAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>Creates the InventoryItem for this product+warehouse pair if it doesn't exist yet, then applies the adjustment.</summary>
    Task<InventoryItemDto> AdjustAsync(AdjustInventoryRequest request, Guid performedByUserId, CancellationToken cancellationToken = default);

    Task TransferAsync(TransferInventoryRequest request, Guid performedByUserId, CancellationToken cancellationToken = default);

    Task<PagedResult<InventoryMovementDto>> GetMovementsAsync(InventoryMovementQueryParameters query, CancellationToken cancellationToken = default);
}
