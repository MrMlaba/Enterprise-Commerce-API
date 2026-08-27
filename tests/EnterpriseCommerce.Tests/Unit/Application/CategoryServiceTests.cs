using EnterpriseCommerce.Application.DTOs.Categories;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class CategoryServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly FakeCacheService _cache = new();
    private readonly CategoryService _sut;

    public CategoryServiceTests()
    {
        _sut = new CategoryService(_db, _cache);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreateAsync_ValidRequest_PersistsCategory()
    {
        var result = await _sut.CreateAsync(new CreateCategoryRequest { Name = "Electronics", Slug = "electronics" });

        Assert.Equal("Electronics", result.Name);
        Assert.Equal(0, result.ProductCount);
    }

    [Fact]
    public async Task CreateAsync_DuplicateSlug_ThrowsDuplicateResourceException()
    {
        await _sut.CreateAsync(new CreateCategoryRequest { Name = "Electronics", Slug = "electronics" });

        await Assert.ThrowsAsync<DuplicateResourceException>(
            () => _sut.CreateAsync(new CreateCategoryRequest { Name = "Electronics 2", Slug = "electronics" }));
    }

    [Fact]
    public async Task GetAllAsync_CountsOnlyNonDiscontinuedProducts()
    {
        var category = new Category { Name = "Electronics", Slug = "electronics" };
        _db.Categories.Add(category);
        _db.Products.Add(new Product { Name = "Active", Description = "d", Sku = "S1", Price = 1m, CategoryId = category.Id, Status = ProductStatus.Active });
        _db.Products.Add(new Product { Name = "Gone", Description = "d", Sku = "S2", Price = 1m, CategoryId = category.Id, Status = ProductStatus.Discontinued });
        await _db.SaveChangesAsync();

        var result = await _sut.GetAllAsync();

        Assert.Equal(1, result.Single().ProductCount);
    }

    [Fact]
    public async Task DeleteAsync_CategoryWithProducts_ThrowsBadRequestException()
    {
        var category = new Category { Name = "Electronics", Slug = "electronics" };
        _db.Categories.Add(category);
        _db.Products.Add(new Product { Name = "P", Description = "d", Sku = "S1", Price = 1m, CategoryId = category.Id });
        await _db.SaveChangesAsync();

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.DeleteAsync(category.Id));
    }

    [Fact]
    public async Task DeleteAsync_CategoryWithoutProducts_Succeeds()
    {
        var category = new Category { Name = "Empty", Slug = "empty" };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        await _sut.DeleteAsync(category.Id);

        Assert.Null(await _db.Categories.FindAsync(category.Id));
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ThrowsNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.UpdateAsync(Guid.NewGuid(), new UpdateCategoryRequest { Name = "X", Slug = "x" }));
    }
}
