namespace EnterpriseCommerce.Application.DTOs.Auth;

public class AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public DateTimeOffset AccessTokenExpiresAt { get; init; }
    public string RefreshToken { get; init; } = string.Empty;
    public DateTimeOffset RefreshTokenExpiresAt { get; init; }
    public UserDto User { get; init; } = null!;
}
