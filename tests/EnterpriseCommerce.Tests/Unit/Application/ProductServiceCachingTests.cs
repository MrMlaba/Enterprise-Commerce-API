using EnterpriseCommerce.Application.Caching;
using EnterpriseCommerce.Application.DTOs.Products;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class ProductServiceCachingTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly FakeCacheService _cache = new();
    private readonly ProductService _sut;
    private readonly Category _category = new() { Name = "Electronics", Slug = "electronics" };

    public ProductServiceCachingTests()
    {
        _sut = new ProductService(_db, _cache);
        _db.Categories.Add(_category);
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private Product AddProduct(string name = "Widget", decimal price = 10m)
    {
        var product = new Product { Name = name, Description = "d", Sku = Guid.NewGuid().ToString("N")[..12], Price = price, CategoryId = _category.Id };
        _db.Products.Add(product);
        _db.SaveChanges();
        return product;
    }

    [Fact]
    public async Task GetByIdAsync_PopulatesCache()
    {
        var product = AddProduct();

        await _sut.GetByIdAsync(product.Id);

        Assert.True(_cache.Contains(CacheKeys.Product(product.Id)));
    }

    [Fact]
    public async Task GetByIdAsync_SecondCall_ReturnsCachedValue_NotFreshDbState()
    {
        var product = AddProduct("Original Name");
        await _sut.GetByIdAsync(product.Id); // warms the cache

        // Mutate the row directly, bypassing ProductService (and therefore its cache invalidation),
        // to prove the second GetByIdAsync call is served from cache rather than re-querying.
        product.Name = "Mutated Directly In DB";
        _db.SaveChanges();

        var result = await _sut.GetByIdAsync(product.Id);

        Assert.Equal("Original Name", result.Name);
    }

    [Fact]
    public async Task UpdateAsync_InvalidatesSingleProductCache()
    {
        var product = AddProduct("Original Name");
        await _sut.GetByIdAsync(product.Id); // warms the cache

        await _sut.UpdateAsync(product.Id, new UpdateProductRequest
        {
            Name = "Updated Name",
            Description = "d",
            Price = 10m,
            CategoryId = _category.Id
        });

        var result = await _sut.GetByIdAsync(product.Id);
        Assert.Equal("Updated Name", result.Name);
    }

    [Fact]
    public async Task GetPagedAsync_SecondIdenticalCall_ReturnsCachedResult()
    {
        AddProduct("A");
        var result1 = await _sut.GetPagedAsync(new ProductQueryParameters());

        AddProduct("B"); // added directly, bypassing CreateAsync's cache invalidation

        var result2 = await _sut.GetPagedAsync(new ProductQueryParameters());

        Assert.Equal(result1.TotalItems, result2.TotalItems); // still 1, served from cache
    }

    [Fact]
    public async Task CreateAsync_BumpsListVersion_SoNextPagedCallSeesNewProduct()
    {
        AddProduct("A");
        await _sut.GetPagedAsync(new ProductQueryParameters()); // warms the v1 list cache

        await _sut.CreateAsync(new CreateProductRequest
        {
            Name = "B",
            Description = "d",
            Sku = "NEW-SKU",
            Price = 5m,
            CategoryId = _category.Id
        });

        var result = await _sut.GetPagedAsync(new ProductQueryParameters());
        Assert.Equal(2, result.TotalItems);
    }

    [Fact]
    public async Task DeleteAsync_InvalidatesBothSingleAndListCaches()
    {
        var product = AddProduct();
        await _sut.GetByIdAsync(product.Id);
        await _sut.GetPagedAsync(new ProductQueryParameters());

        await _sut.DeleteAsync(product.Id);

        Assert.False(_cache.Contains(CacheKeys.Product(product.Id)));
        var result = await _sut.GetPagedAsync(new ProductQueryParameters());
        Assert.Empty(result.Items); // discontinued, excluded — and not served from the stale pre-delete cache
    }
}
