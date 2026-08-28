namespace EnterpriseCommerce.Application.DTOs.Auth;

// Validated by RegisterRequestValidator (Application/Validators/Auth) — see Phase 10 in the README
// for why FluentValidation replaced DataAnnotations here.
public class RegisterRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
}
