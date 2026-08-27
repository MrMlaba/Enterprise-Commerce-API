namespace EnterpriseCommerce.Application.DTOs.Categories;

public class CategoryDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string? Description { get; init; }

    /// <summary>Active (non-discontinued) product count — computed at query time.</summary>
    public int ProductCount { get; init; }
}
