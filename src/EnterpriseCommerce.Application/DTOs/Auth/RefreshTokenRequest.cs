using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Auth;

// Used for both POST /auth/refresh and POST /auth/logout — both operate on a single refresh token.
public class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}
