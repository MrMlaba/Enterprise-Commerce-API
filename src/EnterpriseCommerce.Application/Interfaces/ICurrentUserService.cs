namespace EnterpriseCommerce.Application.Interfaces;

/// <summary>Reads the authenticated user out of the current HTTP request's claims. Implemented in Infrastructure via IHttpContextAccessor.</summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsInRole(string role);
}
