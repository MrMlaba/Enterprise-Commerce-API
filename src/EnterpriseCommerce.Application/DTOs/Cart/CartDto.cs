namespace EnterpriseCommerce.Application.DTOs.Cart;

public class CartDto
{
    public Guid Id { get; init; }
    public IReadOnlyList<CartItemDto> Items { get; init; } = [];

    /// <summary>Sum of every line's UnitPrice * Quantity — computed server-side from current product prices, never trusted from the client.</summary>
    public decimal Subtotal { get; init; }

    /// <summary>Sum of item quantities (not line count) — what a cart icon badge usually shows.</summary>
    public int TotalItems { get; init; }

    /// <summary>Every item in a cart shares one currency (see CartService.AddItemAsync) — null only when the cart is empty.</summary>
    public string? Currency { get; init; }
}

public class CartItemDto
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;

    /// <summary>Current product price — unlike an Order's OrderItem, a cart line is not a price snapshot.</summary>
    public decimal UnitPrice { get; init; }

    public string Currency { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal LineTotal { get; init; }
    public string? ImageUrl { get; init; }
}
