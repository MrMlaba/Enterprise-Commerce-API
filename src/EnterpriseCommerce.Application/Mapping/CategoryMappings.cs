using System.Linq.Expressions;
using EnterpriseCommerce.Application.DTOs.Categories;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.Mapping;

public static class CategoryMappings
{
    public static readonly Expression<Func<Category, CategoryDto>> ToDto = c => new CategoryDto
    {
        Id = c.Id,
        Name = c.Name,
        Slug = c.Slug,
        Description = c.Description,
        ProductCount = c.Products.Count(p => p.Status != ProductStatus.Discontinued)
    };
}
