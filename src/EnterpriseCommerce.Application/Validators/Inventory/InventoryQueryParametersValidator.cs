using EnterpriseCommerce.Application.DTOs.Inventory;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Inventory;

public class InventoryQueryParametersValidator : AbstractValidator<InventoryQueryParameters>
{
    public InventoryQueryParametersValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("page must be at least 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("pageSize must be between 1 and 100.");
    }
}

public class InventoryMovementQueryParametersValidator : AbstractValidator<InventoryMovementQueryParameters>
{
    public InventoryMovementQueryParametersValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("page must be at least 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("pageSize must be between 1 and 100.");
    }
}
