using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Cart;

// ProductId comes from the route, not the body — this only carries the new quantity to set.
public class UpdateCartItemRequest
{
    [Range(1, 1000, ErrorMessage = "quantity must be between 1 and 1000.")]
    public int Quantity { get; init; }
}
