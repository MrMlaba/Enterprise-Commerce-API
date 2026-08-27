using EnterpriseCommerce.Application.DTOs.Categories;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Application.Mapping;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IApplicationDbContext _db;

    public CategoryService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _db.Categories
            .OrderBy(c => c.Name)
            .Select(CategoryMappings.ToDto)
            .ToListAsync(cancellationToken);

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
    }
}
