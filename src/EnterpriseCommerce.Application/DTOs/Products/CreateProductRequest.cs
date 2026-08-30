using EnterpriseCommerce.Domain.Constants;
using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Products;

// Validated by CreateProductRequestValidator (Application/Validators/Products).
public class CreateProductRequest
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string Currency { get; init; } = Currencies.Usd;
    public Guid CategoryId { get; init; }
    public ProductStatus Status { get; init; } = ProductStatus.Active;
    public List<ProductImageRequest> Images { get; init; } = [];
}

public class ProductImageRequest
{
    public string Url { get; init; } = string.Empty;
    public string? AltText { get; init; }
    public int DisplayOrder { get; init; }
    public bool IsPrimary { get; init; }
}
