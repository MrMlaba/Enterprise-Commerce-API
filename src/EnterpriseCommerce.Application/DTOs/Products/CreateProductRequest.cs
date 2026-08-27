using System.ComponentModel.DataAnnotations;
using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Products;

public class CreateProductRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Description { get; init; } = string.Empty;

    [Required, MaxLength(64)]
    public string Sku { get; init; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "price must be greater than zero.")]
    public decimal Price { get; init; }

    [Required]
    public Guid CategoryId { get; init; }

    public ProductStatus Status { get; init; } = ProductStatus.Active;

    public List<ProductImageRequest> Images { get; init; } = [];
}

public class ProductImageRequest
{
    [Required, MaxLength(2048)]
    public string Url { get; init; } = string.Empty;

    [MaxLength(300)]
    public string? AltText { get; init; }

    public int DisplayOrder { get; init; }
    public bool IsPrimary { get; init; }
}
