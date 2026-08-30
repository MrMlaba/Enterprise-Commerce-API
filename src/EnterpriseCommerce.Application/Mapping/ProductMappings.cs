using System.Linq.Expressions;
using EnterpriseCommerce.Application.DTOs.Products;
using EnterpriseCommerce.Domain.Entities;

namespace EnterpriseCommerce.Application.Mapping;

public static class ProductMappings
{
    /// <summary>
    /// EF Core translates this whole expression to SQL when used inside .Select(...) — including
    /// the InventoryItems sum and the Images sub-collection — so paging/filtering stays database-side.
    /// </summary>
    public static readonly Expression<Func<Product, ProductDto>> ToDto = p => new ProductDto
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description,
        Sku = p.Sku,
        Price = p.Price,
        Currency = p.Currency,
        Status = p.Status,
        CategoryId = p.CategoryId,
        CategoryName = p.Category.Name,
        TotalStock = p.InventoryItems.Sum(i => (int?)(i.QuantityOnHand - i.QuantityReserved)) ?? 0,
        Images = p.Images
            .OrderBy(i => i.DisplayOrder)
            .Select(i => new ProductImageDto
            {
                Id = i.Id,
                Url = i.Url,
                AltText = i.AltText,
                DisplayOrder = i.DisplayOrder,
                IsPrimary = i.IsPrimary
            })
            .ToList(),
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };
}
