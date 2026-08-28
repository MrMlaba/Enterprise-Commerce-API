namespace EnterpriseCommerce.Application.DTOs.Auth;

// Validated by LoginRequestValidator (Application/Validators/Auth).
public class LoginRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}
