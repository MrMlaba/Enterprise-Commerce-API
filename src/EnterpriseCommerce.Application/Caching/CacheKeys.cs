using EnterpriseCommerce.Application.DTOs.Products;

namespace EnterpriseCommerce.Application.Caching;

/// <summary>
/// Centralizes cache key construction so ProductService and CategoryService invalidate exactly the
/// same keys they read from. The product list is paginated/filtered/sorted in many combinations, so
/// rather than tracking (or SCANning for, which Redis discourages in production) every list variant's
/// key on invalidation, each key embeds a version number; bumping the version orphans every existing
/// list-cache entry at once, and old entries simply expire via TTL instead of being deleted explicitly.
/// </summary>
public static class CacheKeys
{
    public const string CategoriesAll = "categories:all";
    public const string ProductsListVersion = "products:list:version";

    public static string Product(Guid id) => $"product:{id}";

    public static string ProductsList(long version, ProductQueryParameters query) => string.Join(':',
    [
        "products:list",
        $"v{version}",
        $"p{query.Page}",
        $"s{query.PageSize}",
        $"q{Normalize(query.Search)}",
        $"c{Normalize(query.Category)}",
        $"min{query.MinPrice}",
        $"max{query.MaxPrice}",
        $"by{Normalize(query.SortBy)}",
        $"ord{Normalize(query.SortOrder)}"
    ]);

    private static string Normalize(string? value) => value?.Trim().ToLowerInvariant() ?? string.Empty;
}
