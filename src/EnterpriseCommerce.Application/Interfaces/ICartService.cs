using EnterpriseCommerce.Application.DTOs.Cart;

namespace EnterpriseCommerce.Application.Interfaces;

public interface ICartService
{
    /// <summary>Returns the user's cart, creating an empty one if they don't have one yet.</summary>
    Task<CartDto> GetCartAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Adds to the cart. If the product is already in the cart, increases its quantity rather than duplicating the line.</summary>
    Task<CartDto> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sets a line's quantity to an exact value (not additive, unlike AddItemAsync).</summary>
    Task<CartDto> UpdateItemQuantityAsync(Guid userId, Guid productId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);

    Task<CartDto> RemoveItemAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default);

    Task ClearCartAsync(Guid userId, CancellationToken cancellationToken = default);
}
