namespace EnterpriseCommerce.Infrastructure.Authentication;

/// <summary>
/// Internal collaborator for AuthService — not exposed to Application/API, which only ever see
/// AuthResponse's already-generated token strings via IAuthService.
/// </summary>
public interface IJwtTokenService
{
    (string Token, DateTimeOffset ExpiresAt) GenerateAccessToken(ApplicationUser user, IList<string> roles);

    /// <summary>Generates a new opaque refresh token. Only the hash is ever persisted.</summary>
    (string Token, string TokenHash, DateTimeOffset ExpiresAt) GenerateRefreshToken();

    string HashToken(string token);
}
