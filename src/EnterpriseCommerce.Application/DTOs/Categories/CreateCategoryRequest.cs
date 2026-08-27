using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Categories;

public class CreateCategoryRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required, MaxLength(200)]
    public string Slug { get; init; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; init; }
}
