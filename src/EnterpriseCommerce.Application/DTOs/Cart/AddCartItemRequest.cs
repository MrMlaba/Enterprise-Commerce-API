namespace EnterpriseCommerce.Application.DTOs.Cart;

// Validated by AddCartItemRequestValidator (Application/Validators/Cart).
public class AddCartItemRequest
{
    public Guid ProductId { get; init; }
    public int Quantity { get; init; } = 1;
}
