using EnterpriseCommerce.Application.DTOs.Orders;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Orders;

public class OrderQueryParametersValidator : AbstractValidator<OrderQueryParameters>
{
    public OrderQueryParametersValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("page must be at least 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("pageSize must be between 1 and 100.");
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
    }
}

public class AdminOrderQueryParametersValidator : AbstractValidator<AdminOrderQueryParameters>
{
    public AdminOrderQueryParametersValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("page must be at least 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("pageSize must be between 1 and 100.");
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
    }
}
