using EnterpriseCommerce.Domain.Constants;
using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Products;

// SKU is deliberately not editable here — it's treated as immutable once assigned (barcodes,
// external references, etc. may already depend on it). Create a new product to change it.
// Validated by UpdateProductRequestValidator (Application/Validators/Products).
public class UpdateProductRequest
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string Currency { get; init; } = Currencies.Usd;
    public Guid CategoryId { get; init; }
    public ProductStatus Status { get; init; }
    public List<ProductImageRequest> Images { get; init; } = [];
}
