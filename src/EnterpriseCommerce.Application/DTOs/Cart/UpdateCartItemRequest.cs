namespace EnterpriseCommerce.Application.DTOs.Cart;

// ProductId comes from the route, not the body — this only carries the new quantity to set.
// Validated by UpdateCartItemRequestValidator (Application/Validators/Cart).
public class UpdateCartItemRequest
{
    public int Quantity { get; init; }
}
