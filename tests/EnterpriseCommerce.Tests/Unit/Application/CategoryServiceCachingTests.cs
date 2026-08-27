using EnterpriseCommerce.Application.Caching;
using EnterpriseCommerce.Application.DTOs.Categories;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class CategoryServiceCachingTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly FakeCacheService _cache = new();
    private readonly CategoryService _sut;

    public CategoryServiceCachingTests()
    {
        _sut = new CategoryService(_db, _cache);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task GetAllAsync_PopulatesCache()
    {
        await _sut.GetAllAsync();

        Assert.True(_cache.Contains(CacheKeys.CategoriesAll));
    }

    [Fact]
    public async Task GetAllAsync_SecondCall_ReturnsCachedValue_NotFreshDbState()
    {
        var category = new Category { Name = "Original", Slug = "original" };
        _db.Categories.Add(category);
        _db.SaveChanges();

        await _sut.GetAllAsync(); // warms the cache

        category.Name = "Mutated Directly In DB";
        _db.SaveChanges();

        var result = await _sut.GetAllAsync();

        Assert.Equal("Original", result.Single().Name);
    }

    [Fact]
    public async Task CreateAsync_InvalidatesListCache()
    {
        await _sut.GetAllAsync(); // warms the cache with zero categories

        await _sut.CreateAsync(new CreateCategoryRequest { Name = "Electronics", Slug = "electronics" });

        var result = await _sut.GetAllAsync();
        Assert.Single(result);
    }

    [Fact]
    public async Task UpdateAsync_InvalidatesListCache()
    {
        var created = await _sut.CreateAsync(new CreateCategoryRequest { Name = "Old Name", Slug = "old-name" });
        await _sut.GetAllAsync(); // warms the cache with "Old Name"

        await _sut.UpdateAsync(created.Id, new UpdateCategoryRequest { Name = "New Name", Slug = "old-name" });

        var result = await _sut.GetAllAsync();
        Assert.Equal("New Name", result.Single().Name);
    }
}
