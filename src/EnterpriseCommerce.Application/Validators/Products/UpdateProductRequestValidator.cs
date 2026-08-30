using EnterpriseCommerce.Application.DTOs.Products;
using EnterpriseCommerce.Domain.Constants;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Products;

// No SKU rule here — UpdateProductRequest doesn't have a Sku field; it's immutable after creation (see the DTO).
public class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Price).GreaterThan(0m).WithMessage("price must be greater than zero.");

        RuleFor(x => x.Currency)
            .Must(c => Currencies.All.Contains(c))
            .WithMessage($"currency must be one of: {string.Join(", ", Currencies.All)}.");

        RuleFor(x => x.CategoryId).NotEmpty();
        RuleForEach(x => x.Images).SetValidator(new ProductImageRequestValidator());
    }
}
