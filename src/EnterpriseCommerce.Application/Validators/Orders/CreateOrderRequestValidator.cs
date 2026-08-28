using EnterpriseCommerce.Application.DTOs.Orders;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Orders;

public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        // No NotNull() rule here — ASP.NET Core's implicit-required-for-non-nullable-reference-types
        // (Nullable is enabled project-wide) already flags a missing ShippingAddress via ModelState;
        // adding a duplicate FluentValidation rule would just produce two messages for one error.
        RuleFor(x => x.ShippingAddress).SetValidator(new AddressRequestValidator()).When(x => x.ShippingAddress is not null);
    }
}
