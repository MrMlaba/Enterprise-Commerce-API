using EnterpriseCommerce.Domain.Exceptions;

namespace EnterpriseCommerce.Domain.Entities;

public class CartItem : BaseEntity
{
    public Guid CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; private set; }

    public CartItem()
    {
    }

    public CartItem(Guid cartId, Guid productId, int quantity)
    {
        CartId = cartId;
        ProductId = productId;
        UpdateQuantity(quantity);
    }

    public void UpdateQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new InvalidQuantityException("Cart item quantity must be greater than zero.");

        Quantity = quantity;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Increase(int amount)
    {
        if (amount <= 0)
            throw new InvalidQuantityException("Quantity increase must be greater than zero.");

        UpdateQuantity(Quantity + amount);
    }
}
