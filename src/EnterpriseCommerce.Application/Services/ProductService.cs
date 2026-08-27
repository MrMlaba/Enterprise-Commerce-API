using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.DTOs.Products;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Application.Mapping;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class ProductService : IProductService
{
    private readonly IApplicationDbContext _db;

    public ProductService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<ProductDto>> GetPagedAsync(ProductQueryParameters query, CancellationToken cancellationToken = default)
    {
        var products = _db.Products.Where(p => p.Status != ProductStatus.Discontinued);

        // .ToLower()/.Contains() (rather than the Npgsql-specific EF.Functions.ILike) keeps this
        // query portable across providers — including EF Core's InMemory provider used in unit tests.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = query.Search.Trim().ToLower();
            products = products.Where(p => p.Name.ToLower().Contains(pattern) || p.Description.ToLower().Contains(pattern));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var categorySlug = query.Category.Trim().ToLower();
            products = products.Where(p => p.Category.Slug.ToLower() == categorySlug);
        }

        if (query.MinPrice.HasValue)
            products = products.Where(p => p.Price >= query.MinPrice.Value);

        if (query.MaxPrice.HasValue)
            products = products.Where(p => p.Price <= query.MaxPrice.Value);

        products = ApplySort(products, query.SortBy, query.SortOrder);

        var projected = products.Select(ProductMappings.ToDto);

        return await PagedResult<ProductDto>.CreateAsync(projected, query.Page, query.PageSize, cancellationToken);
    }

    public async Task<ProductDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products
            .Where(p => p.Id == id)
            .Select(ProductMappings.ToDto)
            .FirstOrDefaultAsync(cancellationToken);

        return product ?? throw new NotFoundException(nameof(Product), id);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var categoryExists = await _db.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (!categoryExists)
            throw new NotFoundException(nameof(Category), request.CategoryId);

        var skuTaken = await _db.Products.AnyAsync(p => p.Sku == request.Sku, cancellationToken);
        if (skuTaken)
            throw new DuplicateResourceException($"A product with SKU '{request.Sku}' already exists.");

        var product = new Product
        {
            Name = request.Name,
            Description = request.Description,
            Sku = request.Sku,
            Price = request.Price,
            CategoryId = request.CategoryId,
            Status = request.Status,
            Images = request.Images.Select(ToImageEntity).ToList()
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDto> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        var categoryExists = await _db.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (!categoryExists)
            throw new NotFoundException(nameof(Category), request.CategoryId);

        product.Name = request.Name;
        product.Description = request.Description;
        product.Price = request.Price;
        product.CategoryId = request.CategoryId;
        product.Status = request.Status;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        // RemoveRange guarantees the old images are marked Deleted. New images are added via
        // DbSet.Add (not just product.Images.Add): our entities client-generate their Guid Id in a
        // property initializer, so a plain entity reaching an *already-tracked* parent only through
        // navigation fixup gets its non-default key misread as "existing row" and marked Modified
        // instead of Added. Adding to the DbSet directly tracks it as Added unambiguously.
        _db.ProductImages.RemoveRange(product.Images.ToList());
        product.Images.Clear();

        foreach (var newImage in request.Images.Select(ToImageEntity))
        {
            newImage.ProductId = product.Id;
            _db.ProductImages.Add(newImage);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        product.Status = ProductStatus.Discontinued;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static ProductImage ToImageEntity(ProductImageRequest request) => new()
    {
        Url = request.Url,
        AltText = request.AltText,
        DisplayOrder = request.DisplayOrder,
        IsPrimary = request.IsPrimary
    };

    private static IQueryable<Product> ApplySort(IQueryable<Product> products, string? sortBy, string? sortOrder)
    {
        var descending = string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        return sortBy?.ToLowerInvariant() switch
        {
            "price" => descending ? products.OrderByDescending(p => p.Price) : products.OrderBy(p => p.Price),
            "createdat" => descending ? products.OrderByDescending(p => p.CreatedAt) : products.OrderBy(p => p.CreatedAt),
            _ => descending ? products.OrderByDescending(p => p.Name) : products.OrderBy(p => p.Name)
        };
    }
}
