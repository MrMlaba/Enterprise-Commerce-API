using EnterpriseCommerce.Application.DTOs.Auth;
using FluentValidation;

namespace EnterpriseCommerce.Application.Validators.Auth;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("A valid email address is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Password).NotEmpty();
    }
}
