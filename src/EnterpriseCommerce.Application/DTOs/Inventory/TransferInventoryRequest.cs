using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Inventory;

public class TransferInventoryRequest
{
    [Required]
    public Guid ProductId { get; init; }

    [Required]
    public Guid SourceWarehouseId { get; init; }

    [Required]
    public Guid DestinationWarehouseId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "quantity must be greater than zero.")]
    public int Quantity { get; init; }
}
