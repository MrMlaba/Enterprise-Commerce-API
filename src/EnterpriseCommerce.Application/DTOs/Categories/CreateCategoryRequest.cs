namespace EnterpriseCommerce.Application.DTOs.Categories;

// Validated by CreateCategoryRequestValidator (Application/Validators/Categories).
public class CreateCategoryRequest
{
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string? Description { get; init; }
}
