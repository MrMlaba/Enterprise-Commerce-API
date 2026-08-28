using EnterpriseCommerce.Application.DTOs.Auth;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Auth;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("A valid email address is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(256);

        // Mirrors Identity's own password policy (Infrastructure/DependencyInjection.AddInfrastructure)
        // so a weak password is rejected here, before it ever reaches UserManager.CreateAsync.
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.")
            .MaximumLength(128);

        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
    }
}
