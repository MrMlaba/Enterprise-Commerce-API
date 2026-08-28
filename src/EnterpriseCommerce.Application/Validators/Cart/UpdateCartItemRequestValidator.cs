using EnterpriseCommerce.Application.DTOs.Cart;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Cart;

public class UpdateCartItemRequestValidator : AbstractValidator<UpdateCartItemRequest>
{
    public UpdateCartItemRequestValidator()
    {
        RuleFor(x => x.Quantity).InclusiveBetween(1, 1000).WithMessage("quantity must be between 1 and 1000.");
    }
}
