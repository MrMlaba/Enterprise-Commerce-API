using EnterpriseCommerce.Application.DTOs.Products;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Products;

public class ProductQueryParametersValidator : AbstractValidator<ProductQueryParameters>
{
    public ProductQueryParametersValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("page must be at least 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("pageSize must be between 1 and 100.");

        RuleFor(x => x.MinPrice).GreaterThanOrEqualTo(0m).When(x => x.MinPrice.HasValue)
            .WithMessage("minPrice cannot be negative.");
        RuleFor(x => x.MaxPrice).GreaterThanOrEqualTo(0m).When(x => x.MaxPrice.HasValue)
            .WithMessage("maxPrice cannot be negative.");

        // Cross-field: attached to minPrice's key in the response via the (parent, value) Must overload.
        RuleFor(x => x.MinPrice)
            .Must((query, minPrice) => !minPrice.HasValue || !query.MaxPrice.HasValue || minPrice <= query.MaxPrice)
            .WithMessage("minPrice must be less than or equal to maxPrice.");
    }
}
