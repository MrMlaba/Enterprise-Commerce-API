using EnterpriseCommerce.Application.Caching;
using EnterpriseCommerce.Application.DTOs.Categories;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Application.Mapping;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class CategoryService : ICategoryService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private readonly IApplicationDbContext _db;
    private readonly ICacheService _cache;

    public CategoryService(IApplicationDbContext db, ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<List<CategoryDto>>(CacheKeys.CategoriesAll, cancellationToken);
        if (cached is not null)
            return cached;

        var categories = await _db.Categories
            .OrderBy(c => c.Name)
            .Select(CategoryMappings.ToDto)
            .ToListAsync(cancellationToken);

        await _cache.SetAsync(CacheKeys.CategoriesAll, categories, CacheDuration, cancellationToken);
        return categories;
    }

    // Not cached: the spec's caching examples list GET /categories (the list), not the by-id lookup,
    // and it's a low-traffic endpoint — caching it too would be exactly the "cache everything" this
    // project deliberately avoids.
    public async Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories
            .Where(c => c.Id == id)
            .Select(CategoryMappings.ToDto)
            .FirstOrDefaultAsync(cancellationToken);

        return category ?? throw new NotFoundException(nameof(Category), id);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var slugTaken = await _db.Categories.AnyAsync(c => c.Slug == request.Slug, cancellationToken);
        if (slugTaken)
            throw new DuplicateResourceException($"A category with slug '{request.Slug}' already exists.");

        var category = new Category
        {
            Name = request.Name,
            Slug = request.Slug,
            Description = request.Description
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        await InvalidateCachesAsync(cancellationToken);
        return await GetByIdAsync(category.Id, cancellationToken);
    }

    public async Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);

        if (!string.Equals(category.Slug, request.Slug, StringComparison.Ordinal))
        {
            var slugTaken = await _db.Categories.AnyAsync(c => c.Slug == request.Slug && c.Id != id, cancellationToken);
            if (slugTaken)
                throw new DuplicateResourceException($"A category with slug '{request.Slug}' already exists.");
        }

        category.Name = request.Name;
        category.Slug = request.Slug;
        category.Description = request.Description;
        category.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await InvalidateCachesAsync(cancellationToken);
        return await GetByIdAsync(category.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);

        var hasProducts = await _db.Products.AnyAsync(p => p.CategoryId == id, cancellationToken);
        if (hasProducts)
            throw new BadRequestException("Cannot delete a category that still has products assigned to it.");

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);

        await InvalidateCachesAsync(cancellationToken);
    }

    /// <summary>
    /// A category's name/slug appears inside every cached ProductDto (CategoryName) and drives the
    /// ?category= filter, so a category mutation invalidates the product list cache too, not just its own.
    /// </summary>
    private async Task InvalidateCachesAsync(CancellationToken cancellationToken)
    {
        await _cache.RemoveAsync(CacheKeys.CategoriesAll, cancellationToken);
        await _cache.BumpVersionAsync(CacheKeys.ProductsListVersion, cancellationToken);
    }
}
