using EnterpriseCommerce.Application.DTOs.Cart;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Application.Mapping;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class CartService : ICartService
{
    private readonly IApplicationDbContext _db;

    public CartService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CartDto> GetCartAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);
        return await BuildCartDtoAsync(cart.Id, cancellationToken);
    }

    public async Task<CartDto> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == request.ProductId && p.Status == ProductStatus.Active, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.ProductId);

        var cart = await GetOrCreateCartAsync(userId, cancellationToken);

        // No currency conversion anywhere in this app (see Product.Currency) — a cart mixing, say, a
        // USD line and a EUR line would have no correct way to sum into one Subtotal. Rejecting the
        // add up front is the honest behavior; a real storefront would instead let the customer keep
        // separate carts per currency, which is out of scope for this project.
        var cartCurrency = await _db.CartItems
            .Where(ci => ci.CartId == cart.Id)
            .Select(ci => ci.Product.Currency)
            .FirstOrDefaultAsync(cancellationToken);
        if (cartCurrency is not null && cartCurrency != product.Currency)
        {
            throw new BadRequestException(
                $"Cannot add a {product.Currency}-priced product to a cart that already contains {cartCurrency} items.");
        }

        var existingItem = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == request.ProductId, cancellationToken);

        var newQuantity = (existingItem?.Quantity ?? 0) + request.Quantity;
        await EnsureStockAvailableAsync(product, newQuantity, cancellationToken);

        if (existingItem is not null)
        {
            existingItem.Increase(request.Quantity);
        }
        else
        {
            // DbSet.Add, not cart.Items.Add(...): our entities client-generate their Guid Id in a
            // property initializer, so a new entity reaching an already-tracked parent only through
            // navigation fixup gets misread as an existing row (see ProductService's UpdateAsync note
            // from Phase 5 — the exact same EF Core gotcha applies here).
            _db.CartItems.Add(new CartItem(cart.Id, request.ProductId, request.Quantity));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await BuildCartDtoAsync(cart.Id, cancellationToken);
    }

    public async Task<CartDto> UpdateItemQuantityAsync(Guid userId, Guid productId, UpdateCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);

        var item = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == productId, cancellationToken)
            ?? throw new NotFoundException(nameof(CartItem), productId);

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), productId);

        await EnsureStockAvailableAsync(product, request.Quantity, cancellationToken);

        item.UpdateQuantity(request.Quantity);
        await _db.SaveChangesAsync(cancellationToken);

        return await BuildCartDtoAsync(cart.Id, cancellationToken);
    }

    public async Task<CartDto> RemoveItemAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);

        var item = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == productId, cancellationToken)
            ?? throw new NotFoundException(nameof(CartItem), productId);

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync(cancellationToken);

        return await BuildCartDtoAsync(cart.Id, cancellationToken);
    }

    public async Task ClearCartAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartAsync(userId, cancellationToken);

        var items = await _db.CartItems.Where(ci => ci.CartId == cart.Id).ToListAsync(cancellationToken);
        _db.CartItems.RemoveRange(items);

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Cart> GetOrCreateCartAsync(Guid userId, CancellationToken cancellationToken)
    {
        var cart = await _db.Carts.FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        if (cart is not null)
            return cart;

        cart = new Cart { UserId = userId };
        _db.Carts.Add(cart);
        await _db.SaveChangesAsync(cancellationToken);
        return cart;
    }

    /// <summary>
    /// Best-effort UX check, not a hard guarantee — it doesn't reserve anything. The real reservation
    /// (with proper transactional locking) happens at order creation in Phase 8; someone else could
    /// still buy the last unit between now and then.
    /// </summary>
    private async Task EnsureStockAvailableAsync(Product product, int requestedQuantity, CancellationToken cancellationToken)
    {
        var available = await _db.InventoryItems
            .Where(i => i.ProductId == product.Id)
            .SumAsync(i => (int?)(i.QuantityOnHand - i.QuantityReserved), cancellationToken) ?? 0;

        if (requestedQuantity > available)
            throw new InsufficientStockException(product.Sku, requestedQuantity, available);
    }

    private async Task<CartDto> BuildCartDtoAsync(Guid cartId, CancellationToken cancellationToken)
    {
        var items = await _db.CartItems
            .Where(ci => ci.CartId == cartId)
            .Select(CartMappings.ToDto)
            .ToListAsync(cancellationToken);

        return new CartDto
        {
            Id = cartId,
            Items = items,
            Subtotal = items.Sum(i => i.LineTotal),
            TotalItems = items.Sum(i => i.Quantity),
            Currency = items.Count > 0 ? items[0].Currency : null
        };
    }
}
