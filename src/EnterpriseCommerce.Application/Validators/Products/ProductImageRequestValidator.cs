using EnterpriseCommerce.Application.DTOs.Products;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Products;

public class ProductImageRequestValidator : AbstractValidator<ProductImageRequest>
{
    public ProductImageRequestValidator()
    {
        RuleFor(x => x.Url).NotEmpty().MaximumLength(2048);
        RuleFor(x => x.AltText).MaximumLength(300);
    }
}
