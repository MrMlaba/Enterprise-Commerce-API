namespace EnterpriseCommerce.Application.Interfaces;

/// <summary>Reads the authenticated user out of the current HTTP request's claims. Implemented in Infrastructure via IHttpContextAccessor.</summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsInRole(string role);

    /// <summary>The caller's remote IP, from the current HTTP connection. Available even for anonymous requests (login/register) — unlike UserId/Email, it doesn't depend on being authenticated.</summary>
    string? IpAddress { get; }
}
