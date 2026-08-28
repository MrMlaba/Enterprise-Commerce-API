namespace EnterpriseCommerce.Application.DTOs.Orders;

// Order items are not part of the request body — an order is checked out FROM the current user's
// cart (see README), never built from arbitrary client-supplied line items. This is also what makes
// "never trust client-supplied prices" straightforward: prices come from Product, not from here.
// Validated by CreateOrderRequestValidator (Application/Validators/Orders).
public class CreateOrderRequest
{
    public AddressRequest ShippingAddress { get; init; } = null!;
}
