using EnterpriseCommerce.Application.DTOs.Auth;

namespace EnterpriseCommerce.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default);

    /// <summary>Rotates the presented refresh token: revokes it and issues a new access/refresh token pair.</summary>
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken = default);

    /// <summary>Revokes the presented refresh token. Idempotent — logging out twice is not an error.</summary>
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
