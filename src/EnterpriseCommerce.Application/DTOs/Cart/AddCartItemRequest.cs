using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Cart;

public class AddCartItemRequest
{
    [Required]
    public Guid ProductId { get; init; }

    [Range(1, 1000, ErrorMessage = "quantity must be between 1 and 1000.")]
    public int Quantity { get; init; } = 1;
}
