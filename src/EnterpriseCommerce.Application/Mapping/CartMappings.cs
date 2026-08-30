using System.Linq.Expressions;
using EnterpriseCommerce.Application.DTOs.Cart;
using EnterpriseCommerce.Domain.Entities;

namespace EnterpriseCommerce.Application.Mapping;

public static class CartMappings
{
    public static readonly Expression<Func<CartItem, CartItemDto>> ToDto = ci => new CartItemDto
    {
        ProductId = ci.ProductId,
        ProductName = ci.Product.Name,
        Sku = ci.Product.Sku,
        UnitPrice = ci.Product.Price,
        Currency = ci.Product.Currency,
        Quantity = ci.Quantity,
        LineTotal = ci.Product.Price * ci.Quantity,
        ImageUrl = ci.Product.Images.OrderBy(i => i.DisplayOrder).Select(i => i.Url).FirstOrDefault()
    };
}
