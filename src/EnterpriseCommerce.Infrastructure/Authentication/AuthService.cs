using EnterpriseCommerce.Application.DTOs.Auth;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Domain.Constants;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Exceptions;
using EnterpriseCommerce.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnterpriseCommerce.Infrastructure.Authentication;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _dbContext;
    private readonly IJwtTokenService _tokenService;
    private readonly IAuditService _auditService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext dbContext,
        IJwtTokenService tokenService,
        IAuditService auditService,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
        _tokenService = tokenService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            throw new DuplicateResourceException($"An account with email '{request.Email}' already exists.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, Roles.Customer);
        _logger.LogInformation("New user registered: {Email}", user.Email);

        await _auditService.LogAsync(
            "Register", "User", user.Id.ToString(),
            newValues: new { user.Email, user.FirstName, user.LastName },
            userId: user.Id, userName: user.Email, cancellationToken: cancellationToken);

        return await IssueTokensAsync(user, ipAddress: null, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            _logger.LogWarning("Login failed: no account for {Email}", request.Email);
            await _auditService.LogAsync(
                "LoginFailed", "User", request.Email,
                newValues: new { Reason = "No account with this email" },
                userName: request.Email, cancellationToken: cancellationToken);
            throw new InvalidCredentialsException("Invalid email or password.");
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            _logger.LogWarning(
                "Login failed for {Email}: {Reason}", request.Email, result.IsLockedOut ? "locked out" : "invalid password");
            await _auditService.LogAsync(
                "LoginFailed", "User", user.Id.ToString(),
                newValues: new { Reason = result.IsLockedOut ? "Locked out" : "Invalid password" },
                userId: user.Id, userName: user.Email, cancellationToken: cancellationToken);
            throw new InvalidCredentialsException(
                result.IsLockedOut
                    ? "Account is temporarily locked due to repeated failed login attempts."
                    : "Invalid email or password.");
        }

        _logger.LogInformation("User {Email} logged in", user.Email);
        await _auditService.LogAsync(
            "Login", "User", user.Id.ToString(), userId: user.Id, userName: user.Email, cancellationToken: cancellationToken);

        return await IssueTokensAsync(user, ipAddress, cancellationToken);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var tokenHash = _tokenService.HashToken(refreshToken);
        var existingToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null || !existingToken.IsActive)
            throw new InvalidCredentialsException("Refresh token is invalid or has expired.");

        var user = await _userManager.FindByIdAsync(existingToken.UserId.ToString())
            ?? throw new InvalidCredentialsException("Refresh token is invalid or has expired.");

        var (newToken, newHash, newExpiresAt) = _tokenService.GenerateRefreshToken();
        existingToken.Revoke(newHash);

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newHash,
            ExpiresAt = newExpiresAt,
            CreatedByIp = ipAddress
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        var (accessToken, accessExpiresAt) = _tokenService.GenerateAccessToken(user, roles);

        return new AuthResponse
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = accessExpiresAt,
            RefreshToken = newToken,
            RefreshTokenExpiresAt = newExpiresAt,
            User = MapToDto(user, roles)
        };
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var tokenHash = _tokenService.HashToken(refreshToken);
        var existingToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null || !existingToken.IsActive)
            return; // Already invalid/revoked — logout is idempotent, not an error.

        existingToken.Revoke();
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException(nameof(ApplicationUser), userId);

        var roles = await _userManager.GetRolesAsync(user);
        return MapToDto(user, roles);
    }

    private async Task<AuthResponse> IssueTokensAsync(ApplicationUser user, string? ipAddress, CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var (accessToken, accessExpiresAt) = _tokenService.GenerateAccessToken(user, roles);
        var (refreshToken, refreshHash, refreshExpiresAt) = _tokenService.GenerateRefreshToken();

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAt = refreshExpiresAt,
            CreatedByIp = ipAddress
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = accessExpiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = refreshExpiresAt,
            User = MapToDto(user, roles)
        };
    }

    private static UserDto MapToDto(ApplicationUser user, IList<string> roles) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Roles = roles.ToArray()
    };
}
