using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Products;

public class ProductQueryParameters
{
    [Range(1, int.MaxValue, ErrorMessage = "page must be at least 1.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "pageSize must be between 1 and 100.")]
    public int PageSize { get; init; } = 20;

    public string? Search { get; init; }

    /// <summary>Filters by the category's slug (e.g. "electronics"), not its id.</summary>
    public string? Category { get; init; }

    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }

    /// <summary>One of "name" (default), "price", "createdAt". Unrecognized values fall back to "name".</summary>
    public string? SortBy { get; init; }

    /// <summary>"asc" (default) or "desc".</summary>
    public string? SortOrder { get; init; }
}
