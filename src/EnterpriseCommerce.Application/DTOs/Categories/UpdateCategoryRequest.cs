namespace EnterpriseCommerce.Application.DTOs.Categories;

// Validated by UpdateCategoryRequestValidator (Application/Validators/Categories).
public class UpdateCategoryRequest
{
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string? Description { get; init; }
}
