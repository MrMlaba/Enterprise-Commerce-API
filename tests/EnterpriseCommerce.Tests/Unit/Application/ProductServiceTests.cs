using EnterpriseCommerce.Application.DTOs.Products;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class ProductServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly FakeCacheService _cache = new();
    private readonly ProductService _sut;
    private readonly Category _electronics = new() { Name = "Electronics", Slug = "electronics" };
    private readonly Category _books = new() { Name = "Books", Slug = "books" };

    public ProductServiceTests()
    {
        _sut = new ProductService(_db, _cache);
        _db.Categories.AddRange(_electronics, _books);
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private Product AddProduct(string name, decimal price, Category category, ProductStatus status = ProductStatus.Active, string? sku = null)
    {
        var product = new Product
        {
            Name = name,
            Description = $"{name} description",
            Sku = sku ?? Guid.NewGuid().ToString("N")[..12],
            Price = price,
            CategoryId = category.Id,
            Status = status
        };
        _db.Products.Add(product);
        _db.SaveChanges();
        return product;
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_PersistsProduct()
    {
        var request = new CreateProductRequest
        {
            Name = "Laptop",
            Description = "A laptop",
            Sku = "LAPTOP-001",
            Price = 15999.99m,
            CategoryId = _electronics.Id
        };

        var result = await _sut.CreateAsync(request);

        Assert.Equal("Laptop", result.Name);
        Assert.Equal(_electronics.Id, result.CategoryId);
        Assert.Equal("Electronics", result.CategoryName);
        Assert.Equal(0, result.TotalStock);
    }

    [Fact]
    public async Task CreateAsync_DuplicateSku_ThrowsDuplicateResourceException()
    {
        AddProduct("Existing", 100m, _electronics, sku: "DUP-SKU");
        var request = new CreateProductRequest { Name = "New", Description = "d", Sku = "DUP-SKU", Price = 50m, CategoryId = _electronics.Id };

        await Assert.ThrowsAsync<DuplicateResourceException>(() => _sut.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_UnknownCategory_ThrowsNotFoundException()
    {
        var request = new CreateProductRequest { Name = "New", Description = "d", Sku = "SKU-1", Price = 50m, CategoryId = Guid.NewGuid() };

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(request));
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ThrowsNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetPagedAsync_FiltersBySearchTerm()
    {
        AddProduct("Gaming Laptop", 1000m, _electronics);
        AddProduct("Office Chair", 200m, _books);

        var result = await _sut.GetPagedAsync(new ProductQueryParameters { Search = "laptop" });

        Assert.Single(result.Items);
        Assert.Equal("Gaming Laptop", result.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByCategorySlug()
    {
        AddProduct("Novel", 20m, _books);
        AddProduct("Phone", 800m, _electronics);

        var result = await _sut.GetPagedAsync(new ProductQueryParameters { Category = "books" });

        Assert.Single(result.Items);
        Assert.Equal("Novel", result.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByPriceRange()
    {
        AddProduct("Cheap", 10m, _electronics);
        AddProduct("Mid", 100m, _electronics);
        AddProduct("Expensive", 1000m, _electronics);

        var result = await _sut.GetPagedAsync(new ProductQueryParameters { MinPrice = 50m, MaxPrice = 500m });

        Assert.Single(result.Items);
        Assert.Equal("Mid", result.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_ExcludesDiscontinuedProducts()
    {
        AddProduct("Active Product", 10m, _electronics, ProductStatus.Active);
        AddProduct("Discontinued Product", 10m, _electronics, ProductStatus.Discontinued);

        var result = await _sut.GetPagedAsync(new ProductQueryParameters());

        Assert.Single(result.Items);
        Assert.Equal("Active Product", result.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_SortsByPriceDescending()
    {
        AddProduct("A", 10m, _electronics);
        AddProduct("B", 30m, _electronics);
        AddProduct("C", 20m, _electronics);

        var result = await _sut.GetPagedAsync(new ProductQueryParameters { SortBy = "price", SortOrder = "desc" });

        Assert.Equal(["B", "C", "A"], result.Items.Select(p => p.Name));
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsCorrectPageAndTotals()
    {
        for (var i = 1; i <= 25; i++)
            AddProduct($"Product {i:D2}", i, _electronics);

        var page2 = await _sut.GetPagedAsync(new ProductQueryParameters { Page = 2, PageSize = 10, SortBy = "price" });

        Assert.Equal(10, page2.Items.Count);
        Assert.Equal(25, page2.TotalItems);
        Assert.Equal(3, page2.TotalPages);
        Assert.Equal("Product 11", page2.Items[0].Name);
    }

    [Fact]
    public async Task DeleteAsync_SoftDeletes_DoesNotRemoveRow()
    {
        var product = AddProduct("To Delete", 10m, _electronics);

        await _sut.DeleteAsync(product.Id);

        var stillExists = await _db.Products.FindAsync(product.Id);
        Assert.NotNull(stillExists);
        Assert.Equal(ProductStatus.Discontinued, stillExists.Status);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesImageSet()
    {
        var product = AddProduct("With Images", 10m, _electronics);
        _db.ProductImages.Add(new ProductImage { ProductId = product.Id, Url = "https://old.example/a.png" });
        await _db.SaveChangesAsync();

        var request = new UpdateProductRequest
        {
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            CategoryId = product.CategoryId,
            Status = product.Status,
            Images = [new ProductImageRequest { Url = "https://new.example/b.png", IsPrimary = true }]
        };

        var result = await _sut.UpdateAsync(product.Id, request);

        Assert.Single(result.Images);
        Assert.Equal("https://new.example/b.png", result.Images[0].Url);
    }
}
