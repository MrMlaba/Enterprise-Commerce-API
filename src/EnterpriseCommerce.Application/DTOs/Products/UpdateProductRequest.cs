using System.ComponentModel.DataAnnotations;
using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Products;

// SKU is deliberately not editable here — it's treated as immutable once assigned (barcodes,
// external references, etc. may already depend on it). Create a new product to change it.
public class UpdateProductRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Description { get; init; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "price must be greater than zero.")]
    public decimal Price { get; init; }

    [Required]
    public Guid CategoryId { get; init; }

    public ProductStatus Status { get; init; }

    public List<ProductImageRequest> Images { get; init; } = [];
}
