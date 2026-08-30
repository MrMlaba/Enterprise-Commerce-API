using EnterpriseCommerce.Application.DTOs.Products;
using EnterpriseCommerce.Domain.Constants;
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

        RuleFor(x => x.Currency)
            .Must(c => Currencies.All.Contains(c))
            .WithMessage($"currency must be one of: {string.Join(", ", Currencies.All)}.");

        RuleFor(x => x.CategoryId).NotEmpty();

        RuleForEach(x => x.Images).SetValidator(new ProductImageRequestValidator());
    }
}
