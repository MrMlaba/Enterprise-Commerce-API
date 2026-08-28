using EnterpriseCommerce.Application.DTOs.Products;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Products;

public class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);

        RuleFor(x => x.Sku)
            .NotEmpty()
            .MaximumLength(64)
            .Matches("^[A-Za-z0-9-]+$").WithMessage("SKU may only contain letters, numbers, and hyphens.");

        RuleFor(x => x.Price).GreaterThan(0m).WithMessage("price must be greater than zero.");

        RuleFor(x => x.CategoryId).NotEmpty();

        RuleForEach(x => x.Images).SetValidator(new ProductImageRequestValidator());
    }
}
