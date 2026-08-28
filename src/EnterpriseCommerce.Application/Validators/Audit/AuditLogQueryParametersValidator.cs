using EnterpriseCommerce.Application.DTOs.Audit;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Audit;

public class AuditLogQueryParametersValidator : AbstractValidator<AuditLogQueryParameters>
{
    public AuditLogQueryParametersValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("page must be at least 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("pageSize must be between 1 and 100.");

        RuleFor(x => x.From)
            .Must((query, from) => !from.HasValue || !query.To.HasValue || from <= query.To)
            .WithMessage("from must be less than or equal to to.");
    }
}
