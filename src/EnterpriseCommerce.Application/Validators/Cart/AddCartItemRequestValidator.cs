using EnterpriseCommerce.Application.DTOs.Cart;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Cart;

public class AddCartItemRequestValidator : AbstractValidator<AddCartItemRequest>
{
    public AddCartItemRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).InclusiveBetween(1, 1000).WithMessage("quantity must be between 1 and 1000.");
    }
}
