using EnterpriseCommerce.Application.DTOs.Categories;

namespace EnterpriseCommerce.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);

    Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Throws BadRequestException if the category still has products assigned to it.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
